# Reglas de trabajo de FarmeORT

## Alcance
- Seguir los requisitos y decisiones de la tarea actual.
- Mantener la arquitectura y las convenciones existentes.
- Consultar si hay requisitos contradictorios o ambigüedades
  que cambien el comportamiento esperado.

## TDD
- Dividir el trabajo en bloques pequeños y verificables.
- RED: escribir los tests del bloque, ejecutarlos y comprobar
  que fallen por el motivo esperado. Hacer commit de los tests.
- GREEN: implementar lo mínimo necesario y ejecutar los tests
  del bloque y las suites afectadas. Hacer commit cuando pasen.
- No debilitar las pruebas para hacerlas pasar.
- Refactorizar cuando aporte una mejora concreta, mantener
  los tests verdes y hacer un commit separado.
- Completar cada bloque antes de empezar el siguiente.

## Commits
- Crear commits locales con cambios de la tarea.
- Usar mensajes breves en inglés con prefijos:
  test:, feat:, fix: o refactor:.

## Cierre
- Ejecutar la suite completa antes de dar la tarea por terminada.
- Informar brevemente los commits, resultados y pendientes.
- Evitar reproducir archivos completos en el informe.