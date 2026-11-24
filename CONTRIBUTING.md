# Flujo de trabajo

## Ramas
- `main`: siempre estable. Solo recibe cambios por Pull Request.
- `feature/<modulo>-<tarea>`: p. ej. `feature/agenda-disponibilidad`.
- `fix/<descripcion>` y `docs/<descripcion>` para correcciones y documentación.

## Commits (Conventional Commits, en español)
Formato: `tipo(alcance): descripción en imperativo`

Tipos: `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, `db`.

Ejemplos:
- `feat(agenda): agrega consulta de disponibilidad por doctor`
- `db(cobro): crea restricción única de referencia de pago`
- `test(citas): cubre cancelación de cita confirmada`

Reglas:
- Un commit = un cambio lógico pequeño que compile.
- Commitear al terminar cada tarea, no al final del día.
- Cada integrante usa su propio usuario de Git para que el historial refleje el aporte real.

## Pull Requests
1. Crear la rama desde `main` actualizado.
2. Abrir PR con la plantilla y enlazar el issue.
3. La otra persona revisa y aprueba. Se integra con *Merge commit* para conservar los commits de la rama.
4. Borrar la rama integrada.

## Base de datos
Todo cambio de esquema es un script nuevo y numerado en `database/` (`002_...sql`). No se edita un script ya integrado.

## Seguridad
- Nunca subir contraseñas, cadenas de conexión reales ni datos de pacientes. Use `.env` (ignorado por Git) y `.env.example`.
- Los datos de prueba deben ser ficticios.
