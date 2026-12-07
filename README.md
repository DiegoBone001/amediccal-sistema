# Sistema web de historia clínica y gestión administrativa para Amediccal Center

Trabajo de titulación - Tecnológico Universitario Rumiñahui.
Autores: Diego Bone, Lizbeht Chacasaguay.

## Alcance
- Usuarios y roles (admin, atención, enfermería, doctor, financiero, paciente)
- Pacientes y admisión
- Agendamiento por especialidad, servicio y disponibilidad del doctor
- Cobros anticipados con validación manual y recibos
- Historia clínica (formulario 008 y hoja de evolución y prescripciones)
- Auditoría de accesos (LOPDP)

## Stack
C# / ASP.NET Core · SQL Server 2022 · Docker · Git y GitHub

## Estructura
| Carpeta | Contenido |
|---|---|
| `src/` | Código de la aplicación |
| `tests/` | Pruebas automatizadas |
| `database/` | Scripts SQL numerados (`001_schema.sql`, ...) |
| `docs/` | Documentación y diagrama ER (`docs/er`) |

## Puesta en marcha
```bash
cp .env.example .env            # defina una contraseña propia en .env
docker compose up -d            # SQL Server en localhost:1433
```
Luego ejecute `database/001_schema.sql` con SSMS, Azure Data Studio o `sqlcmd`.

### Ejecutar la aplicación
```bash
dotnet restore
dotnet build Amediccal.sln
dotnet run --project src/Amediccal.Web
```

Configure la contraseña sin escribirla en `appsettings.json`:

```powershell
$env:MSSQL_SA_PASSWORD = "CambiaEstaClave_123"
dotnet run --project src/Amediccal.Web
```

También puede usar una cadena completa mediante `ConnectionStrings__Amediccal`.

## Flujo de trabajo
Ver [CONTRIBUTING.md](CONTRIBUTING.md).
