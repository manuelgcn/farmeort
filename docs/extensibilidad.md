# Guía de extensibilidad de FarmeORT

FarmeORT tiene dos puntos de extensión:

| Qué se extiende | Mecanismo | ¿Recompilar la aplicación? | Quién lo hace |
|---|---|---|---|
| **Importadores de skills** | Plugin: una dll en `Plugins/`, cargada por reflection | No, ni reiniciar | Un tercero, sin el código de FarmeORT |
| **Reglas de ELO** (factor K) | Dato: el Administrador las crea desde la aplicación | No | El Administrador |
| **Fórmula de ELO** | Estrategia: una clase nueva que implementa `IEloCalculator` | Sí | Un desarrollador del equipo |

Las secciones 1 a 6 están escritas para quien programa un importador: alcanza con este documento y con `FarmeORT.SkillImporters.Abstractions.dll`. La sección 7 cubre el ELO.

## 1. Qué referenciar

Un importador referencia **una sola dll**: `FarmeORT.SkillImporters.Abstractions.dll`. Esa dll no depende de ningún otro proyecto de FarmeORT. Viene en la raíz de la aplicación publicada (`Aplicación/`) y, en el repositorio, en `src/FarmeORT.SkillImporters.Abstractions/bin/<Configuración>/net10.0/`.

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <Reference Include="FarmeORT.SkillImporters.Abstractions">
      <HintPath>lib\FarmeORT.SkillImporters.Abstractions.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>

</Project>
```

**`<Private>false</Private>` es obligatorio.** Hace que el build no copie la dll del contrato a la carpeta de salida. El contrato lo aporta la aplicación: el plugin tiene que usar ese mismo `ISkillImporter`, porque una segunda copia cargada sería otro tipo y ningún importador sería asignable al de la aplicación. Por eso la aplicación se protege: una dll en `Plugins/` que se llame como el contrato no se carga, y el plugin se resuelve contra el contrato de la aplicación (lo comprueba `ContractCopiedWithPluginIsNotLoadedAgain`). Igual no hay que distribuirla: es un archivo que sobra y que puede quedar desactualizado.

El importador no puede referenciar `FarmeORT.Domain` ni ningún otro assembly de la solución: solo devuelve datos (`ImportedSkill`), y las reglas de las skills las aplica FarmeORT.

## 2. El contrato, campo por campo

Todo está en el espacio de nombres `FarmeORT.SkillImporters.Abstractions`.

### `ISkillImporter`

```csharp
public interface ISkillImporter
{
    string Name { get; }
    IReadOnlyList<ImporterParameter> Parameters { get; }
    IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments);
}
```

| Miembro | Para qué sirve | Reglas |
|---|---|---|
| `Name` | Identifica al importador en el menú y en la URL: `POST /api/v1/skill-importers/{Name}/imports`. | Se compara **exacto y distinguiendo mayúsculas**: `CSV` y `csv` son distintos (`csv` da 404 `SkillImporterNotFound`). Tiene que ser único y seguro para una URL (letras, dígitos, `-`). Si dos importadores se llaman igual, se usa el primero que se carga, y ese orden no está garantizado. |
| `Parameters` | Describe lo que el Administrador tiene que completar. El front arma el formulario con esta lista, así que un importador nuevo no cambia ni la API ni la pantalla. | Ver `ImporterParameter`. |
| `Import(arguments)` | Lee la fuente y devuelve las skills leídas. | `arguments` trae los valores que mandó el Administrador, con el `Name` de cada parámetro como clave. Los obligatorios ya llegan validados (ver §5). |

### `ImporterParameter`

```csharp
public sealed record ImporterParameter(string Name, string Label, ImporterParameterType Type, bool Required);
```

| Campo | Significado |
|---|---|
| `Name` | Clave del argumento en `arguments` y en el cuerpo del `POST` (`{ "arguments": { "path": "…" } }`). |
| `Label` | Texto que ve el Administrador en el formulario y en el mensaje de error si falta. |
| `Type` | Tipo de dato. Por ahora el único valor es `ImporterParameterType.Text`: las rutas se escriben como texto, sin subir archivos (supuesto de `aclaraciones-foro-ob2.md`, punto 3). |
| `Required` | Si es `true`, FarmeORT rechaza la importación con 400 antes de llamar a `Import` cuando falta o está en blanco. |

### `ImportedSkill`

```csharp
public sealed record ImportedSkill(string? Code, string? Name, string? Description, string? Category, string? Difficulty);
```

Todos los campos son texto opcional, **también la dificultad**. El importador solo traduce la fuente: no valida. Cada skill pasa después por el mismo alta del catálogo (2.2), que es el único lugar donde viven las reglas.

| Campo | Cómo lo interpreta FarmeORT |
|---|---|
| `Code` | Código de la skill: de 5 a 20 caracteres alfanuméricos, único sin distinguir mayúsculas. |
| `Name` | De 3 a 40 caracteres, recortado. |
| `Description` | De 20 a 300 caracteres, recortado. |
| `Category` | `Gestual`, `Vocal`, `Baile` o `Meme`, sin distinguir mayúsculas. Un número (`"1"`) o una combinación no se aceptan. |
| `Difficulty` | Se convierte con `int.TryParse`: un entero de 1 a 5. Un texto que no es número se rechaza con el mismo motivo que una dificultad fuera de rango. |

### `SkillImportSourceException`

```csharp
public sealed class SkillImportSourceException(string message, Exception? innerException = null) : Exception(message, innerException);
```

Se lanza cuando **la fuente entera** no se puede leer: el archivo no existe, no se puede abrir o no tiene el formato esperado. Su mensaje le llega al Administrador. Una fila con datos inválidos **no** es motivo para lanzarla: esa fila se devuelve igual y FarmeORT la rechaza con su motivo.

## 3. Ejemplo mínimo: un importador CSV

Un archivo con una skill por línea, `code;name;description;category;difficulty`:

```csharp
using FarmeORT.SkillImporters.Abstractions;

namespace Acme.SkillImporters.Csv;

// Una skill por línea: code;name;description;category;difficulty
public sealed class CsvSkillImporter : ISkillImporter
{
    public string Name => "CSV";

    public IReadOnlyList<ImporterParameter> Parameters { get; } =
        [new ImporterParameter("path", "Ruta del archivo CSV en el servidor", ImporterParameterType.Text, Required: true)];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(arguments["path"]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new SkillImportSourceException("El archivo no existe o no se puede abrir.", exception);
        }

        return lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(';'))
            .Select(fields => new ImportedSkill(
                fields.ElementAtOrDefault(0),
                fields.ElementAtOrDefault(1),
                fields.ElementAtOrDefault(2),
                fields.ElementAtOrDefault(3),
                fields.ElementAtOrDefault(4)))
            .ToList();
    }
}
```

Requisitos para que FarmeORT lo encuentre:
- la clase es concreta (no abstracta) y no es genérica abierta;
- tiene un **constructor público sin parámetros** (FarmeORT la crea con `Activator.CreateInstance`, sin inyección de dependencias);
- el constructor no lanza excepciones.

Para compilarlo, con el `.csproj` de §1 y la dll del contrato en `lib/`:

```bash
dotnet build -c Release
```

La carpeta `bin/Release/net10.0/` tiene que contener `Acme.SkillImporters.Csv.dll` y **no** `FarmeORT.SkillImporters.Abstractions.dll`.

Los importadores `JSON` y `XML` de la solución (`src/FarmeORT.SkillImporters.Json/JsonSkillImporter.cs` y `src/FarmeORT.SkillImporters.Xml/XmlSkillImporter.cs`) siguen el mismo contrato y sirven como ejemplos más completos.

## 4. Instalación

1. Copiar `Acme.SkillImporters.Csv.dll` a la carpeta `Plugins/` de la aplicación. La carpeta sale de la configuración `Plugins:Path` de `appsettings.json` (por defecto `Plugins`) y es relativa a la carpeta de la aplicación, no al directorio de trabajo, que en IIS es otro.
2. Si el importador usa dlls propias (una librería de CSV, por ejemplo), van en la misma carpeta, junto a la suya.
3. **No hace falta reiniciar.** La carpeta se recorre en cada `GET /api/v1/skill-importers`, así que el importador aparece en el menú del front en el pedido siguiente.

Detalles de la carga:
- La dll se lee como bytes y no queda bloqueada: se puede reemplazar o borrar con la aplicación corriendo.
- Si se reemplaza una dll, se carga la versión nueva, pero la anterior queda en memoria hasta reiniciar.

Verificado el 2026-11-13 con la API publicada en Release y este mismo `CsvSkillImporter`. Antes de copiar la dll, `GET /api/v1/skill-importers` devolvía `JSON` y `XML`. Después de copiarla, sin reiniciar:

```json
[
  { "name": "CSV", "parameters": [ { "name": "path", "label": "Ruta del archivo CSV en el servidor", "type": "Text", "required": true } ] },
  { "name": "JSON", "parameters": [ { "name": "path", "label": "Ruta del archivo JSON en el servidor", "type": "Text", "required": true } ] },
  { "name": "XML", "parameters": [ { "name": "path", "label": "Ruta del archivo XML en el servidor", "type": "Text", "required": true } ] }
]
```

### Si el importador no aparece en el menú

FarmeORT ignora en silencio lo que no puede usar, para que un plugin roto no oculte a los demás. Revisar, en orden:

| Síntoma probable | Causa |
|---|---|
| No aparece ningún importador del plugin | La dll no está en la carpeta de `Plugins:Path` o no es un assembly .NET. Una copia del contrato junto al plugin no es la causa: la aplicación la ignora. |
| No aparece un importador concreto | La clase es abstracta o genérica abierta, no tiene un constructor público sin parámetros, o su constructor lanza una excepción. |
| No aparece ninguno del plugin, que usa otra librería | Falta la dll de esa dependencia en `Plugins/`. |
| Aparece, pero el `POST` da 404 | La URL usa otro nombre o con otras mayúsculas que `Name`. |

## 5. Qué valida FarmeORT y cómo informa los rechazos

La importación es `POST /api/v1/skill-importers/{name}/imports`, solo para el Administrador, con el cuerpo `{ "arguments": { "<Name del parámetro>": "<valor>" } }`. El flujo completo está en el diagrama de secuencia `diagramas/secuencia-importar-skills.png`.

| Situación | Respuesta |
|---|---|
| No existe un importador con ese `name` | **404** `SkillImporterNotFound` |
| Falta un parámetro `Required` o está en blanco | **400** `Validation`, con el `Label` en el mensaje |
| `Import` lanza `SkillImportSourceException` | **400** `SkillImportSourceUnreadable`, con el mensaje del importador |
| `Import` lanza cualquier otra excepción | **500**. No se guarda ninguna skill: FarmeORT lee toda la fuente antes de dar de alta la primera. |
| Falla algo inesperado mientras se dan de alta las skills (no una regla de 2.2) | **500**: se corta el lote. Las skills ya dadas de alta quedan, porque cada una tiene su propia transacción; la que estaba en curso se revierte. |
| `Import` devuelve `null` | Se trata como una lista vacía: `200 OK` con `imported: 0`. |
| Una skill no cumple las reglas de 2.2 o su código ya existe | Esa skill se rechaza y el resto sigue: `200 OK` con la lista `rejected`. |

Cada rechazo indica la **posición** de la skill en la lista que devolvió el importador (empezando en 1), su código y el motivo, con el mismo mensaje que el alta manual. Un elemento `null` de la lista se rechaza como una skill sin datos.

Cada skill importada queda en la auditoría con el nombre del importador («Se importó la skill 'CSV001' con el importador 'CSV'.») y el Administrador responsable.

Respuestas reales con el `CsvSkillImporter` (2026-11-13). Con un archivo de dos líneas, la segunda con un código de 3 caracteres:

```json
{ "imported": 1, "rejected": [ { "position": 2, "code": "CSV", "reason": "El código de la skill debe tener entre 5 y 20 caracteres." } ] }
```

Sin el argumento `path`:

```json
{ "status": 400, "error": "Validation", "message": "Falta el argumento obligatorio 'path' (Ruta del archivo CSV en el servidor).", "details": [] }
```

Con una ruta que no existe:

```json
{ "status": 400, "error": "SkillImportSourceUnreadable", "message": "El importador 'CSV' no pudo leer la fuente: El archivo no existe o no se puede abrir.", "details": [] }
```

Con `csv` en minúscula en la URL:

```json
{ "status": 404, "error": "SkillImporterNotFound", "message": "No existe un importador de skills llamado 'csv'.", "details": [] }
```

## 6. Cómo funciona la carga por dentro

![Clases de la importación por plugins](diagramas/clases-plugins-importadores.png)

- `FarmeORT.SkillImporters.Abstractions` no referencia nada. Dependen de ella los plugins y la aplicación.
- `ISkillImporterProvider` vive en `IBusinessLogic`. `SkillImportService` lo recibe por inyección y no sabe que hay reflection.
- `PluginSkillImporterProvider` (`src/FarmeORT.BusinessLogic/PluginSkillImporterProvider.cs`) es la única clase que conoce la carpeta. Se registra en `src/FarmeORT.WebApi/Program.cs` con la ruta de `Plugins:Path`.
- La WebApi **no** referencia los proyectos `Json` y `Xml`. Su build copia cada dll a `Plugins/` (`CopyToWebApiPlugins` en su `.csproj`), y el publish de la WebApi copia esa carpeta (`PublishPlugins`).

![Carga de los plugins en GetImporters](diagramas/secuencia-carga-plugins.png)

En cada `GetImporters()`:
1. Lista los `*.dll` de la carpeta. Si la carpeta no existe, no hay importadores.
2. Cada dll pasa por un caché por ruta y fecha de modificación. Solo si cambió, la lee como bytes y la carga con `Assembly.Load(byte[])`. La que se llama como el contrato no se carga.
3. Toma los tipos que implementan `ISkillImporter`, son concretos, no genéricos y tienen constructor público sin parámetros, y los crea con `Activator.CreateInstance`.
4. Si un plugin pide una dependencia que la aplicación no tiene, el evento `AppDomain.AssemblyResolve` la busca como `<nombre>.dll` en la misma carpeta y la carga con el mismo caché.

Por qué `Assembly.Load(byte[])` y no `LoadFrom` o un `AssemblyLoadContext` propio: la bitácora del 2026-10-31 (D4, D5) compara las alternativas.

## 7. Punto de extensión del ELO

El ELO **no** es un plugin. Tiene dos niveles, según qué cambie.

### 7.1 Una regla nueva es un dato

Lo que distingue a una regla de otra, según la letra, es el **factor K**. Una regla (`EloRule`) es un dato que el Administrador crea y modifica desde la pantalla de reglas de ELO (`/api/v1/elo-rules`), sin programar ni recompilar:
- nombre recortado, de 3 a 30 caracteres, único sin distinguir mayúsculas;
- K entero de 0 a 64 (con K = 0 el ELO no cambia).

Cada torneo tiene su regla, que se elige al crearlo o modificarlo. Al fallar una batalla, `BattleService` toma el K de la regla del torneo y se lo pasa a la fórmula. La migración `AddEloRules` crea la regla «Estándar» (K = 32), que es la del Ob1. Decisión D1 en la bitácora del 2026-10-21.

### 7.2 Una fórmula nueva es una clase

La fórmula vive detrás de `IEloCalculator` (`src/FarmeORT.IBusinessLogic/IEloCalculator.cs`):

```csharp
public interface IEloCalculator
{
    (int WinnerElo, int LoserElo) Calculate(int winnerElo, int loserElo, int kFactor);
}
```

La implementación actual es `StandardEloCalculator`: la fórmula clásica de Elo, redondeada, con un piso de 100 puntos. Para cambiar la fórmula:

1. Crear en `FarmeORT.BusinessLogic` una clase que implemente `IEloCalculator`. Recibe el ELO de cada jugador antes de la batalla y el K de la regla del torneo, y devuelve el ELO nuevo de cada uno. La clase decide su propio piso, si lo tiene.
2. Cambiar el registro en `src/FarmeORT.WebApi/Program.cs`:

   ```csharp
   builder.Services.AddSingleton<IEloCalculator, MiNuevaFormula>();
   ```

3. Recompilar y publicar.

No cambian ni `BattleService` ni `Battle.Resolve`: el servicio recibe `IEloCalculator` inyectado y le pasa `Calculate` al dominio como función, porque el dominio no conoce `IBusinessLogic`. Hay **una sola fórmula activa** para toda la aplicación. Las reglas (K) siguen siendo por torneo.

Por qué no se cargan fórmulas como plugins: la letra pide reglas configurables por K, y eso se resuelve con datos. Una fórmula nueva es un cambio de diseño poco frecuente que el equipo hace con un cambio de una línea en la composición.

## 8. Conceptos del curso

- **OCP:** un importador nuevo es una dll nueva y una fórmula nueva es una clase nueva. En ningún caso se modifica el código que las usa (`SkillImportService`, `BattleService`).
- **DIP:** la aplicación y los plugins dependen de la abstracción `FarmeORT.SkillImporters.Abstractions`, no uno del otro. `SkillImportService` depende de `ISkillImporterProvider` y `BattleService` de `IEloCalculator`.
- **Strategy:** `IEloCalculator` con `StandardEloCalculator`, elegida en `Program.cs`. `ISkillImporter` también es una estrategia, elegida por nombre en cada pedido.
- **Reflection e independencia de librerías:** los importadores se descubren en ejecución. El contrato es un assembly aparte, reutilizable y sin dependencias.
- **Configuración por datos frente a extensión por código:** las reglas de ELO son datos porque cambian en ejecución; la fórmula es código porque cambia con el diseño.
