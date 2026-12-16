# Sistema web de historia clínica y gestión administrativa para Amediccal Center

Trabajo de titulación - Tecnológico Universitario Rumiñahui.
Autores: Diego Bone, Lizbeth Chacasaguay.

## Alcance
El sistema lo usa solo el personal de la clínica. Los roles son administrador, admisión, enfermería, doctor y cobros.

- Usuarios y roles, con auditoría de quién consulta o modifica cada historia (LOPDP)
- Pacientes y admisión, con consentimiento informado
- Historia clínica (formulario 008 y hoja de evolución y prescripciones)
- Cobros: pago anticipado y cobro de la atención, con recibos, tarifa de consulta por franja horaria, conceptos y reporte

Fuera del alcance actual: agenda de citas y disponibilidad de doctores (guardada en `database/futuro/`), portal del paciente y pasarela de pagos.

## Stack
C# / ASP.NET Core · SQL Server 2022 · Docker · Git y GitHub

## Estructura
| Carpeta | Contenido |
|---|---|
| `src/` | Código de la aplicación |
| `tests/` | Pruebas automatizadas |
| `database/` | Scripts SQL numerados (`001_schema.sql`, `002_ajusta_alcance.sql`, ...) |
| `database/futuro/` | Scripts de funciones fuera del alcance actual |
| `docs/` | Documentación y diagrama ER (`docs/er`) |

## Puesta en marcha
```bash
cp .env.example .env            # defina una contraseña propia en .env
docker compose up -d            # SQL Server en localhost:1433
```
Ejecute en orden `database/001_schema.sql` y `database/002_ajusta_alcance.sql` con SSMS, Azure Data Studio o `sqlcmd`.

## Flujo de trabajo
Ver [CONTRIBUTING.md](CONTRIBUTING.md).
