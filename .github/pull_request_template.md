<!-- Título del PR: "OD2-XX: …". Rama: feature/OD2-XX-slug (o fix/OD2-XX-slug). -->

## Ticket

OD2-XX

## Qué cambia

## Cómo probarlo

## DoD backend
<!-- Borrar esta sección si el PR es solo de front. -->
- [ ] Rama `feature/OD2-XX-slug` creada desde `develop`; PR con esta plantilla y la clave del ticket.
- [ ] Commits rojo → verde → refactor, un test por commit rojo y el test siempre antes del código.
- [ ] Tests en Domain, BusinessLogic y WebApi, más integración si toca auth o persistencia. Cobertura de al menos 90 % en las clases nuevas.
- [ ] `dotnet format` aplicado; Build, Test y Analysis en verde.
- [ ] Los rechazos usan la excepción correcta (400, 401, 403, 404 o 409) y dan un mensaje explícito.
- [ ] En este mismo PR, lo que corresponda:
  - la sección de `docs/especificacion-api.md`;
  - la entrada de la bitácora, si hubo una decisión;
  - el diagrama de secuencia en Astah, si la funcionalidad es relevante;
  - los requests de Postman, verificados con newman;
  - la migración, si cambió el modelo.
- [ ] Review del 2.º dueño con al menos un comentario técnico. Merge commit y rama borrada.
- [ ] Jira: el asignado es el autor; el ticket pasa a En revisión al abrir el PR y a Finalizada al mergear.

## DoD frontend
<!-- Borrar esta sección si el PR es solo de backend. -->
- [ ] Rama, PR y review con las mismas reglas del DoD backend.
- [ ] La pantalla funciona contra la API real con cada rol involucrado (y como anónimo si es pública); las rutas que exigen un rol tienen su guard de rol.
- [ ] Muestra los rechazos de la API (`message` y `details`).
- [ ] Las validaciones del formulario replican los límites de la letra; el backend sigue siendo la fuente de verdad.
- [ ] Tiene estados de carga, vacío y error.
- [ ] Pide confirmación antes de las acciones que cambian un estado (cancelar, suspender, desactivar).
- [ ] Los textos están en español y los estados se muestran con nombres legibles.
- [ ] `ng build` termina sin errores y no hay errores en la consola.
- [ ] No hay URLs fuera de `environment.ts`.
- [ ] Captura o GIF de la pantalla abajo.

## Captura / GIF
