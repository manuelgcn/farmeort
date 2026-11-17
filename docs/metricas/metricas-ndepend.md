# Métricas de diseño con NDepend

Valores que alimentan el capítulo de métricas del PDF (OD2-131).

## Cómo se obtuvieron

- **Herramienta:** NDepend 2027.1.1, con licencia de evaluación.
- **Fecha y código:** 16/11/2026, sobre `develop` en `c0970d3`, compilado en Release.
- **Alcance:** los 11 assemblies productivos de `src/`. No se incluyen los proyectos de test ni el front, como pide la letra.
- **Extracción:** los valores se leyeron del análisis (`.ndar`) con NDepend.API.
- **Archivos fuera del repo** (`documentacion-fuera-del-repo/ndepend/`):
  - el proyecto `FarmeORT.ndproj`;
  - el reporte HTML;
  - `abstraccion-inestabilidad.py`, el script que dibuja el gráfico.

## Definiciones

NDepend cuenta el acoplamiento en **tipos**, no en assemblies:

- **Ca** (acoplamiento aferente): tipos de otros assemblies que usan tipos de este.
- **Ce** (acoplamiento eferente): tipos externos que usa este assembly. Incluye los del framework, como `System.*`, EF Core y ASP.NET Core.
- **H** = (R + 1) / N: cohesión relacional, donde R son las relaciones entre tipos internos y N la cantidad de tipos. NDepend recomienda valores entre 1,5 y 4,0.
- **A**: tipos abstractos e interfaces sobre el total de tipos.
- **I** = Ce / (Ca + Ce): inestabilidad.
- **D** = |A + I − 1| / √2: distancia a la secuencia principal.
- **D'** = |A + I − 1|: la distancia normalizada.

## Valores por assembly

| Assembly | Tipos | Ca | Ce | H | A | I | D | D' |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| FarmeORT.Exceptions | 56 | 43 | 4 | 0,93 | 0,00 | 0,09 | 0,65 | 0,91 |
| FarmeORT.Domain | 23 | 125 | 62 | 1,48 | 0,00 | 0,33 | 0,47 | 0,67 |
| FarmeORT.IBusinessLogic | 37 | 55 | 42 | 0,49 | 0,54 | 0,43 | 0,02 | 0,03 |
| FarmeORT.IDataAccess | 10 | 31 | 30 | 0,20 | 0,90 | 0,49 | 0,28 | 0,39 |
| FarmeORT.SkillImporters.Abstractions | 5 | 13 | 20 | 0,80 | 0,20 | 0,61 | 0,14 | 0,19 |
| FarmeORT.Models | 54 | 30 | 69 | 0,57 | 0,00 | 0,70 | 0,21 | 0,30 |
| FarmeORT.BusinessLogic | 23 | 1 | 194 | 0,26 | 0,00 | 0,99 | 0,00 | 0,01 |
| FarmeORT.DataAccess | 56 | 1 | 183 | 1,07 | 0,00 | 0,99 | 0,00 | 0,01 |
| FarmeORT.WebApi | 40 | 0 | 250 | 1,55 | 0,00 | 1,00 | 0,00 | 0,00 |
| FarmeORT.SkillImporters.Json | 4 | 0 | 46 | 1,00 | 0,00 | 1,00 | 0,00 | 0,00 |
| FarmeORT.SkillImporters.Xml | 4 | 0 | 45 | 1,00 | 0,00 | 1,00 | 0,00 | 0,00 |

![Abstracción e inestabilidad de los assemblies productivos](abstraccion-inestabilidad.png)

## Dependencias entre assemblies de la solución

Las dependencias salen del mismo análisis; no se listan las del framework.

| Assembly | Usa | Lo usan |
|---|---|---|
| Exceptions | — | Domain, DataAccess, BusinessLogic, Models, WebApi |
| Domain | Exceptions | IDataAccess, DataAccess, IBusinessLogic, BusinessLogic, Models, WebApi |
| SkillImporters.Abstractions | — | IBusinessLogic, BusinessLogic, Models, WebApi, SkillImporters.Json, SkillImporters.Xml |
| IBusinessLogic | Domain, SkillImporters.Abstractions | BusinessLogic, Models, WebApi |
| IDataAccess | Domain | DataAccess, BusinessLogic, WebApi |
| Models | Domain, IBusinessLogic, Exceptions, SkillImporters.Abstractions | WebApi |
| BusinessLogic | IBusinessLogic, IDataAccess, Domain, Exceptions, SkillImporters.Abstractions | WebApi |
| DataAccess | IDataAccess, Domain, Exceptions | WebApi |
| WebApi | DataAccess, IDataAccess, IBusinessLogic, BusinessLogic, Exceptions, Domain, Models, SkillImporters.Abstractions. Usa BusinessLogic y DataAccess solo para registrarlos en DI. | — |
| SkillImporters.Json / .Xml | SkillImporters.Abstractions | Nadie: se cargan por reflection desde `Plugins/`. |
