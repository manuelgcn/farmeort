# FarmeORT - Reglas de trabajo

## Alcance

- Los requisitos funcionales de la letra oficial tienen prioridad.
- Jira define el alcance, criterios de aceptación, flujo y DoD de la tarea actual.
- No adelantar funcionalidades pertenecientes a otras tareas.
- Mantener la arquitectura y convenciones existentes.
- Consultar ante contradicciones o ambigüedades que cambien el comportamiento esperado.

## TDD

- Trabajar en bloques pequeños y coherentes.
- RED: escribir los tests primero, ejecutarlos y verificar que fallen por el motivo esperado. Commit de tests.
- GREEN: implementar lo mínimo necesario, ejecutar el bloque y las suites afectadas. Commit cuando quede verde.
- No debilitar tests para hacerlos pasar.
- Refactorizar solo cuando aporte una mejora concreta, con tests verdes y commit separado.
- Completar cada bloque antes de comenzar el siguiente.

## Commits

- Crear commits locales durante la tarea.
- Usar mensajes breves en inglés con prefijos:
  `test:`, `feat:`, `fix:` o `refactor:`.
- No hacer push, merge ni borrar ramas sin indicación explícita.

## Cierre

- Después de cada GREEN, contrastar brevemente el estado con los criterios de Jira.
- Ejecutar la suite completa antes de considerar terminada la tarea.
- Verificar build, format, tests y cobertura requerida.
- Informar al final commits realizados, resultados, decisiones y pendientes.
- Evitar reproducir archivos completos en el informe salvo que sea necesario.

## Límites de automatización

- No modificar Postman, documentación, bitácoras ni entregables externos salvo pedido explícito.
- No agregar scripts auxiliares permanentes para diagnóstico salvo que sean necesarios para el producto.