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

## Cómo ejecutar el proyecto

### Requisitos
- .NET 8 SDK
- Docker Desktop (con el motor en ejecución)
- Git

### 1. Levantar la base de datos
1. Copie `.env.example` a `.env` y escriba una clave para `MSSQL_SA_PASSWORD`.
   Debe tener mínimo 8 caracteres con mayúscula, minúscula, número y símbolo. No suba `.env` a Git.
2. Inicie SQL Server y espere a que el estado sea `healthy`:

   ```
   docker compose up -d
   docker compose ps
   ```
3. Cargue las tablas (cambie `TU_CLAVE` por la clave del `.env`). La opción `-I` es necesaria:

   ```
   docker cp database/001_schema.sql amediccal-sql:/tmp/001_schema.sql
   docker exec amediccal-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "TU_CLAVE" -C -I -f 65001 -i /tmp/001_schema.sql
   ```

### 2. Guardar la conexión (sin clave en el código)

```
dotnet user-secrets init --project src/Amediccal.Web
dotnet user-secrets set "ConnectionStrings:Amediccal" "Server=localhost,1433;Database=AmediccalDB;User Id=sa;Password=TU_CLAVE;TrustServerCertificate=True" --project src/Amediccal.Web
```

### 3. Ejecutar la aplicación

```
dotnet run --project src/Amediccal.Web
```

Abra `http://localhost:5185`. En la terminal debe aparecer "Conexion a AmediccalDB establecida."

### Reiniciar la base desde cero

```
docker compose down -v
docker compose up -d
```

Luego repita el paso 3 de "Levantar la base de datos".