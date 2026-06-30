# Cambios Realizados - Banco de Alimentos BCAJ2026
**Fecha:** 15 de Mayo 2026

---

## ¿Qué se mejoró? — Resumen rápido

| Área | Qué cambió |
|------|-----------|
| 🔐 Seguridad | Las contraseñas ya NO se guardan en texto plano |
| 📦 Salida de Alimentos | Ahora puedes **editar** una salida ya registrada |
| 📦 Salida de Alimentos | Puedes registrar salidas de **días anteriores** |
| 📋 Ver Entregas (tarjetas) | Cada tarjeta tiene botón para **registrar la salida** directamente |
| 🔍 Registrar Entregas | Al buscar por apellido, aparecen **todos** los que tienen ese apellido con casillas para marcarlos |
| 🗂️ Menú lateral | Reorganizado por secciones con íconos |

---

## 1. 🔐 Seguridad — Contraseñas Encriptadas

### ¿Qué pasaba antes?
Las contraseñas se guardaban tal cual en la base de datos.
Si alguien accedía a la BD, podía ver todas las contraseñas directamente.

```
Ejemplo antes:
PassUsu = "mi123clave"   ← visible para cualquiera
```

### ¿Qué hay ahora?
Las contraseñas se convierten a un código irreversible (hash SHA-256) antes de guardarse.

```
Ejemplo ahora:
PassUsu = "K7gNU3sdo+OL0wNhqoVWhr3g6s1xYv72ol/pe/Unols="  ← nadie puede leerla
```

### ⚠️ Acción requerida
Las cuentas que ya existían antes de este cambio tienen la contraseña guardada en formato antiguo.
**Esas cuentas necesitan resetear su contraseña** usando la opción "Olvidé mi contraseña", o registrar una cuenta nueva.

### Archivos modificados
- `Controllers/AccesoController.cs` — Registro, Login y Cambio de contraseña
- `Data/AppDBContext.cs` — Columna ampliada de 30 a 100 caracteres
- Base de datos — Migración aplicada automáticamente

---

## 2. 📦 Salida de Alimentos — Editar una Salida Existente

### ¿Qué pasaba antes?
Una vez que registrabas una salida de alimentos, **no podías modificarla**. Si te equivocabas en un alimento o su peso, no había forma de corregirlo.

### ¿Qué hay ahora?
En la pantalla **"Ver Salidas"** cada tarjeta tiene un botón **"Editar"**.

Al entrar a Editar puedes:
- ✅ Cambiar el nombre de un alimento
- ✅ Cambiar la categoría/proveedor
- ✅ Cambiar el peso (Kg)
- ✅ Agregar nuevos alimentos al kit
- ✅ Eliminar alimentos que sobraron por error
- ✅ Editar las observaciones

**Lo importante:** cada alimento aparece **solo una vez** aunque internamente exista un registro por cada familia atendida. Ves y editas el resumen, no los detalles repetidos.

### Archivos modificados
- `Controllers/AdministradorController.cs` — Acciones `EditarSalida` (GET y POST)
- `ViewModels/EditarSalidaVM.cs` — Nuevo ViewModel creado
- `ViewModels/ItemSalidaVM.cs` — Se le agregó campo `Id_Alimento`
- `Views/Administrador/EditarSalida.cshtml` — Vista nueva creada
- `Views/Administrador/DetalleSalida.cshtml` — Se agregó botón "Editar"
- `Views/Shared/_ItemSalidaRow.cshtml` — Soporte para campo oculto de ID

---

## 3. 📦 Salida de Alimentos — Registrar para Fechas Anteriores

### ¿Qué pasaba antes?
La salida de alimentos solo podía registrarse **el mismo día** en que se hicieron las entregas.
Si un día olvidaste registrar la salida, al día siguiente ya no podías.

### ¿Qué hay ahora?
Puedes registrar la salida de alimentos para **cualquier fecha anterior** donde existan entregas registradas.

Desde dónde puedes acceder:
- **"Ver Entregas" (tarjetas)** → botón "Registrar Salida" en cada tarjeta de fecha
- **"Ver Reporte de Entrega"** → botón "Salida" (ya existía, ahora funciona con la fecha correcta)
- **Menú lateral** → "Registrar Salida" con un selector de fecha

En el formulario el campo de **fecha es editable** y muestra un aviso si ya existe una salida para esa fecha.

### Archivos modificados
- `Controllers/AdministradorController.cs` — `RegistrarSalidaCompleta` acepta parámetro de fecha
- `Views/Administrador/RegistrarSalidaCompleta.cshtml` — Input de fecha editable, HTML corregido
- `Views/Empadro/MenuRecibido.cshtml` — Botones de acción en tarjetas

---

## 4. 📋 Ver Entregas — Tarjetas con Botones de Acción

### ¿Qué pasaba antes?
Las tarjetas de la pantalla **"Ver Entregas"** solo eran un enlace que llevaba al reporte del día. No había más opciones visibles.

### ¿Qué hay ahora?
Cada tarjeta ahora tiene **dos botones** en la parte inferior:

```
┌─────────────────────────────────────┐
│  15 Mayo 2025         [  12  ]      │
│  Viernes                            │
│  12 beneficiarios atendidos         │
├──────────────────┬──────────────────┤
│  👁️ Ver Reporte   │  📦 Registrar Salida │
└──────────────────┴──────────────────┘
```

- **"Ver Reporte"** → abre el listado de beneficiarios de ese día
- **"Registrar Salida"** → abre el formulario de salida de kits con esa fecha ya cargada

### Archivos modificados
- `Views/Empadro/MenuRecibido.cshtml` — Rediseño de tarjetas con botones

---

## 5. 🔍 Registrar Entregas — Búsqueda por Apellido Mejorada

### ¿Qué pasaba antes?
Si buscabas por apellido y había **más de un beneficiario** con ese apellido, el sistema mostraba un mensaje diciendo cuántos encontró pero **no te mostraba quiénes eran**. Quedabas sin poder hacer nada.

### ¿Qué hay ahora?
Cuando buscas por apellido y hay múltiples resultados, aparece una **tabla completa** con todos los beneficiarios que tienen ese apellido.

La tabla muestra para cada uno:
| Casilla | Apellidos | Nombres | DNI | Flia. | Última Entrega | Estado |
|---------|-----------|---------|-----|-------|---------------|--------|
| ☑ | García | Juan Carlos | 12345678 | 4 | 10/04/2025 | ✅ APTO |
| 🚫 | García | María Elena | 87654321 | 3 | 02/05/2025 | ❌ YA RECIBIÓ |
| ☑ | García | Pedro José | 11223344 | 5 | Nunca | ✅ APTO |

- Los que **pueden recibir** tienen una casilla que puedes marcar ✅
- Los que **ya recibieron este mes** aparecen bloqueados con 🚫
- Marcas a quienes recibieron y presionas **"Registrar Seleccionados"** para guardar todos a la vez

**La validación de una vez por mes se mantiene igual.**

### Archivos modificados
- `Controllers/EmpadroController.cs` — `ControlEntrega` calcula estado por beneficiario + acción `ConfirmarEntregasMultiples`
- `ViewModels/EntregaVM.cs` — Campo `ListaBeneficiariosConEstado` agregado
- `ViewModels/BeneficiarioEstadoVM.cs` — Nuevo ViewModel creado
- `Views/Empadro/ControlEntrega.cshtml` — Tabla de selección múltiple

---

## 6. 🗂️ Menú Lateral Reorganizado

### ¿Qué pasaba antes?
El menú lateral era una lista plana de 7 enlaces sin orden visual claro.

### ¿Qué hay ahora?
El menú está organizado en **4 secciones** con íconos:

```
MENÚ PRINCIPAL
─────────────────────
BENEFICIARIOS
  👤 Registrar Empadronado
  👥 Ver Empadronados
─────────────────────
ENTREGAS
  📥 Registrar Entregas
  📅 Ver Entregas
─────────────────────
SALIDAS DE KITS
  📦 Registrar Salida
  📊 Ver Salidas
─────────────────────
CATEGORÍAS
  🏷️ Registrar Categoría
  🏷️ Ver Categorías
```

### Archivos modificados
- `Views/Shared/_Layout.cshtml` — Reorganización y estilos del sidebar

---

## 7. 🎨 Mejoras Visuales Generales

Se mejoró el diseño manteniendo los **mismos colores (rojo y amarillo)** pero con mejor organización:

| Pantalla | Mejora |
|----------|--------|
| **Registrar Salida** | HTML corregido (había un error de botón), layout más limpio |
| **Ver Salidas** | Tarjetas con botones Ver / Editar / Nueva Salida |
| **Ver Detalle Salida** | Botón "Editar" visible en la cabecera, número de salida visible |
| **Ver Entregas (tarjetas)** | Rediseño con botones de acción |
| **Control de Entregas** | Panel de resultados múltiples con tabla organizada |
| **Editar Salida** | Vista nueva, limpia y estructurada |

---

## Archivos Nuevos Creados

| Archivo | Para qué sirve |
|---------|----------------|
| `ViewModels/BeneficiarioEstadoVM.cs` | Datos de cada beneficiario con su estado APTO/NO APTO |
| `ViewModels/EditarSalidaVM.cs` | Datos del formulario de editar salida |
| `Views/Administrador/EditarSalida.cshtml` | Pantalla para editar una salida registrada |
| `Migrations/..._AmpliarPassUsu_Hashing.cs` | Migración de base de datos (columna contraseña de 30 a 100 chars) |

---

## Archivos Modificados

| Archivo | Qué se cambió |
|---------|--------------|
| `Controllers/AccesoController.cs` | Hash SHA-256 en login, registro y cambio de contraseña |
| `Controllers/AdministradorController.cs` | EditarSalida, fecha en RegistrarSalidaCompleta, imports limpiados |
| `Controllers/EmpadroController.cs` | ControlEntrega con estados, ConfirmarEntregasMultiples |
| `Data/AppDBContext.cs` | Columna PassUsu ampliada a 100 caracteres |
| `ViewModels/ItemSalidaVM.cs` | Campo Id_Alimento agregado |
| `ViewModels/EntregaVM.cs` | Campo ListaBeneficiariosConEstado agregado |
| `Views/Administrador/RegistrarSalidaCompleta.cshtml` | Fecha editable, HTML corregido |
| `Views/Administrador/ReporteSalidas.cshtml` | Botones Ver/Editar/Nueva en tarjetas |
| `Views/Administrador/DetalleSalida.cshtml` | Botón Editar en header |
| `Views/Empadro/MenuRecibido.cshtml` | Tarjetas con botones de acción |
| `Views/Empadro/ControlEntrega.cshtml` | Tabla multi-selección por apellido |
| `Views/Shared/_Layout.cshtml` | Menú lateral por secciones con íconos |
| `Views/Shared/_ItemSalidaRow.cshtml` | Campo oculto Id_Alimento |

---

## ⚠️ Cosas que debes hacer después de actualizar

1. **Resetear contraseñas existentes** — Todas las cuentas creadas antes de este cambio necesitan resetear su contraseña usando "Olvidé mi contraseña".

2. **La base de datos ya fue actualizada** — La migración se aplicó automáticamente, no necesitas hacer nada más en la BD.

3. **No se eliminó ninguna funcionalidad existente** — Todo lo que funcionaba antes sigue funcionando igual.
