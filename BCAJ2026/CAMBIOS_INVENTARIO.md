# Cambios y Agregaciones — Módulo de Inventario de Alimentos
**Proyecto:** BCAJ2026 — Banco de Alimentos  
**Fecha:** 20/05/2026  

---

## 1. BASE DE DATOS

### Tabla `Alimentos` — 3 columnas nuevas
| Campo | Tipo | Valor por defecto | Descripción |
|---|---|---|---|
| `Unidad` | int | 0 | Número de unidades (paquetes, cajas, items) |
| `Calorias` | decimal(10,2) | 0 | Calorías por unidad individual |
| `EsInventario` | bit | false | `true` = ingresado al inventario oficial |

> Los alimentos creados por versiones anteriores del sistema tienen `EsInventario = false`  
> y siguen referenciados por sus DetalleSalidas históricas sin problema.

### Migration creada manualmente
- **Archivo:** `Migrations/20260520000001_AgregarInventarioAlimentos.cs`
- **Designer:** `Migrations/20260520000001_AgregarInventarioAlimentos.Designer.cs`
- **Snapshot actualizado:** `Migrations/AppDBContextModelSnapshot.cs`

### Auto-migración al iniciar
- **Archivo modificado:** `Program.cs`
- Se agregó `db.Database.Migrate()` en el startup para que la migration se aplique  
  automáticamente la primera vez que se ejecute la aplicación.

---

## 2. MODELOS

### `Models/Alimento.cs` — MODIFICADO
**Campos agregados:**
```csharp
public int Unidad { get; set; }          // Número de unidades
public decimal Calorias { get; set; }    // Calorías por unidad
public bool EsInventario { get; set; }   // true = item del inventario
```
También se eliminó el import innecesario de `DocumentFormat.OpenXml.Math`.

### `Data/AppDBContext.cs` — MODIFICADO
Se agregaron configuraciones para los nuevos campos en `OnModelCreating`:
```csharp
tb.Property(a => a.Unidad).HasDefaultValue(0);
tb.Property(a => a.Calorias).HasPrecision(10, 2).HasDefaultValue(0m);
tb.Property(a => a.EsInventario).HasDefaultValue(false);
```

---

## 3. VIEW MODELS

### `ViewModels/InventarioAlimentoVM.cs` — NUEVO
ViewModel para el formulario de ingreso y edición de alimentos en el inventario.  
Campos: `Id_Alimento`, `NombreAlimento`, `FechaVencimiento`, `Unidad`, `CantidadKg`,  
`Calorias`, `ID_Categoria`, `CategoriasDisponibles`.

### `ViewModels/InventarioListadoVM.cs` — NUEVO
ViewModel para mostrar cada alimento en el listado del inventario.  
Campos: `Id_Alimento`, `NombreAlimento`, `FechaVencimiento`, `Unidad`,  
`CantidadKgTotal`, `CantidadKgUsada`, `CantidadKgDisponible`, `Calorias`,  
`NombreCategoria`, `PorVencer` (bool), `Vencido` (bool).

> `CantidadKgDisponible = CantidadKgTotal - SUM(DetalleSalida.Peso)` para ese alimento.  
> `PorVencer = true` cuando la fecha de vencimiento está entre hoy y los próximos 5 días.

### `ViewModels/ItemSalidaVM.cs` — MODIFICADO
Campos agregados:
```csharp
public string NombreCategoria { get; set; }              // Para mostrar en edición
public IEnumerable<SelectListItem>? AlimentosDisponibles { get; set; }  // Dropdown inventario
```
Se eliminó el `[Required]` de `NombreAlimento` e `ID_Categoria` ya que ahora  
el alimento se selecciona del inventario por `Id_Alimento`.

---

## 4. CONTROLADOR

### `Controllers/AdministradorController.cs` — MODIFICADO

#### Acciones NUEVAS agregadas:

| Acción | Método | Ruta | Descripción |
|---|---|---|---|
| `VerInventario` | GET | `/Administrador/VerInventario` | Lista todos los alimentos de inventario agrupados por categoría |
| `IngresarAlimento` | GET | `/Administrador/IngresarAlimento` | Muestra formulario de alta |
| `IngresarAlimento` | POST | `/Administrador/IngresarAlimento` | Guarda nuevo alimento con `EsInventario = true` |
| `EditarAlimento` | GET | `/Administrador/EditarAlimento/{id}` | Muestra formulario de edición |
| `EditarAlimento` | POST | `/Administrador/EditarAlimento` | Guarda cambios del alimento |
| `EliminarAlimento` | POST | `/Administrador/EliminarAlimento` | Elimina alimento del inventario |

> **Lógica de eliminación:**  
> - Si el alimento NO tiene DetalleSalidas → se elimina físicamente de la BD.  
> - Si el alimento SÍ tiene DetalleSalidas (fue usado en salidas) → **soft delete**:  
>   se pone `EsInventario = false` para preservar el historial pero sacarlo del inventario visible.

#### Método helper privado NUEVO:
```csharp
private async Task<List<SelectListItem>> ObtenerAlimentosInventarioSelect()
```
Retorna la lista de alimentos de inventario disponibles (con kg disponible calculado),  
agrupados por categoría, para usar en los dropdowns de las vistas de salidas.

#### `RegistrarSalidaCompleta` GET — MODIFICADO
- Ya no carga categorías, ahora carga `ObtenerAlimentosInventarioSelect()`.
- Pasa el resultado como `ViewBag.AlimentosInventario`.
- Inicia con lista de items vacía (antes tenía 1 item pre-cargado).
- Muestra aviso si no hay alimentos en inventario.

#### `RegistrarSalidaCompleta` POST — MODIFICADO
**Cambio principal:** Ya NO crea registros nuevos en la tabla `Alimentos`.  
Antes:
```csharp
var nuevoAlimento = new Alimento { NombreAlimento = ..., Peso = 0, ... };
_context.Alimentos.Add(nuevoAlimento);
```
Ahora: usa directamente `item.Id_Alimento` del inventario para crear los `DetalleSalida`.

#### `EditarSalida` GET — MODIFICADO
- Carga `ObtenerAlimentosInventarioSelect()` y lo pasa como `ViewBag.AlimentosInventario`.
- Popula `NombreCategoria` en cada `ItemSalidaVM` para mostrar en la tabla.

#### `EditarSalida` POST — MODIFICADO (cambio importante)
**Lógica completamente reescrita:**
1. Identifica qué alimentos ya están en la salida (existentes).
2. Identifica qué alimentos fueron enviados por el form (submitted).
3. **Items removidos:** solo elimina sus `DetalleSalida` — **NUNCA elimina el `Alimento` del inventario**.
4. **Items existentes actualizados:** actualiza solo el campo `Peso` en sus `DetalleSalida`.
5. **Items nuevos:** crea `DetalleSalida` apuntando al alimento seleccionado del inventario.

Antes eliminaba el registro `Alimento` de la BD al quitar un item de la salida.  
Ahora los alimentos del inventario son permanentes.

---

## 5. VISTAS

### `Views/Administrador/IngresarAlimento.cshtml` — NUEVA
Formulario para registrar un nuevo alimento en el inventario.  
**Campos del formulario:**
- Nombre del alimento
- Categoría (dropdown de categorías existentes)
- Fecha de vencimiento (date picker)
- Cantidad de unidades (número entero)
- Cantidad total en kg
- Calorías por unidad

### `Views/Administrador/EditarAlimento.cshtml` — NUEVA
Mismo formulario que `IngresarAlimento` pero pre-poblado para editar.  
Incluye hidden input para `Id_Alimento`.

### `Views/Administrador/VerInventario.cshtml` — NUEVA
Vista principal del inventario con:

**Tabla por categoría:**
- Agrupa alimentos por `Nombre_Categoria`
- Columnas: Alimento, Unidades, Kg Total, Kg Usado, **Kg Disponible**, Cal/Unidad, Vencimiento, Acciones
- Filas coloreadas: rojo tenue = vencido, amarillo tenue = por vencer
- Etiquetas `[VENCIDO]` y `[POR VENCER]` junto al nombre
- Totales por categoría al pie de cada grupo

**Modal de notificación por vencimiento:**
- Aparece automáticamente al cargar la página si hay alimentos que vencen en ≤5 días
- Lista cada alimento próximo a vencer con su categoría y fecha exacta
- Botón "Aceptar" para cerrar
- Usa `localStorage` con clave `expiry_notify_dismissed_date`:
  - Si la fecha guardada = hoy → no muestra el modal
  - Si es diferente → muestra el modal
  - Al hacer clic en "Aceptar" → guarda la fecha de hoy
  - Al día siguiente → vuelve a aparecer si el alimento sigue en inventario

### `Views/Administrador/RegistrarSalidaCompleta.cshtml` — MODIFICADO
**Cambio principal en la tabla de alimentos:**  
Antes: texto libre para nombre + dropdown de categorías.  
Ahora: **dropdown de inventario** agrupado por categoría, muestra kg disponibles.

```
Antes → [ Nombre texto ] [ Categoría ▼ ] [ Peso ]
Ahora → [ Alimento del inventario ▼ (con kg disp.) ] [ Peso por familia ]
```

- Si no hay alimentos en inventario, el botón "Añadir" queda deshabilitado  
  y se muestra un aviso con enlace a "Ingresar alimentos".
- La tabla inicia vacía; el usuario agrega items con el botón "Añadir Alimento".
- Validación en tiempo real del formulario antes de habilitar el botón "Registrar".

### `Views/Administrador/EditarSalida.cshtml` — MODIFICADO
**Nueva estructura de la tabla:**

| Tipo de fila | Nombre | Categoría | Peso/Familia | Quitar |
|---|---|---|---|---|
| Items existentes | Texto estático (solo lectura) | Texto estático | Input editable | Botón |
| Items nuevos | `<select>` del inventario | (auto) | Input nuevo | Botón |

- Items ya guardados en la salida: se muestran como texto (no editables en nombre/categoría),  
  solo se puede cambiar el peso por familia o eliminarlo.
- Para agregar nuevos items: botón "Agregar Alimento del Inventario" → fila nueva con dropdown.
- Las filas nuevas se distinguen visualmente con fondo verde claro.

### `Views/Administrador/MenuPrincipal.cshtml` — MODIFICADO
Se reorganizó el menú principal en secciones:

**Sección "Inventario de Alimentos" (nueva):**
- Tarjeta `Ingresar Alimentos` → `/Administrador/IngresarAlimento`
- Tarjeta `Ver Inventario` → `/Administrador/VerInventario`

**Sección "Entrega de Kits (Chakipa)"** (existente, sin cambios de funcionalidad):
- Tarjeta `Chakipa` → `/Empadro/MenuEmpa`

**Sección "Configuración"** (existente):
- Tarjeta `Categorías / Proveedores` → `/Administrador/VerCategorias`

---

## 6. FLUJOS COMPLETOS

### Flujo: Ingresar alimento al inventario
```
Admin → MenuPrincipal → "Ingresar Alimentos"
     → IngresarAlimento (GET) → formulario
     → POST → Alimento creado con EsInventario=true
     → Redirige a VerInventario con mensaje de éxito
```

### Flujo: Ver inventario con alertas
```
Admin → MenuPrincipal → "Ver Inventario"
     → VerInventario (GET)
     → Calcula kgDisponible = kgTotal - SUM(DetalleSalida.Peso)
     → Si hay alimentos con vencimiento ≤5 días y no fue descartado hoy:
         → Modal se abre automáticamente
         → Admin presiona "Aceptar" → modal cierra, no vuelve hoy
         → Mañana: si el alimento sigue ahí → modal vuelve a aparecer
```

### Flujo: Registrar salida (nuevo)
```
Admin → RegistrarSalidaCompleta (GET)
     → Carga dropdown con alimentos EsInventario=true que tienen kg disponible
     → Admin selecciona fecha + alimentos + peso por familia
     → POST → crea SalidaAlimento + DetalleSalida (apuntando a inventario)
     → NO crea nuevos registros en tabla Alimentos
     → kgDisponible en inventario se reduce automáticamente (calculado)
```

### Flujo: Editar salida (nuevo)
```
Admin → EditarSalida (GET)
     → Muestra items existentes como texto estático + peso editable
     → Admin puede: cambiar pesos, quitar items, agregar nuevos del inventario
     → POST:
         Items removidos  → elimina solo sus DetalleSalida
         Items actualizados → actualiza Peso en sus DetalleSalida
         Items nuevos     → crea DetalleSalida con Id_Alimento del inventario
         Tabla Alimentos  → nunca se modifica desde aquí
```

---

## 7. ARCHIVOS MODIFICADOS / CREADOS

| Archivo | Tipo |
|---|---|
| `Models/Alimento.cs` | Modificado |
| `Data/AppDBContext.cs` | Modificado |
| `Program.cs` | Modificado |
| `Controllers/AdministradorController.cs` | Modificado (grande) |
| `ViewModels/ItemSalidaVM.cs` | Modificado |
| `ViewModels/InventarioAlimentoVM.cs` | **Nuevo** |
| `ViewModels/InventarioListadoVM.cs` | **Nuevo** |
| `Views/Administrador/IngresarAlimento.cshtml` | **Nuevo** |
| `Views/Administrador/EditarAlimento.cshtml` | **Nuevo** |
| `Views/Administrador/VerInventario.cshtml` | **Nuevo** |
| `Views/Administrador/RegistrarSalidaCompleta.cshtml` | Modificado |
| `Views/Administrador/EditarSalida.cshtml` | Modificado |
| `Views/Administrador/MenuPrincipal.cshtml` | Modificado |
| `Migrations/20260520000001_AgregarInventarioAlimentos.cs` | **Nuevo** |
| `Migrations/20260520000001_AgregarInventarioAlimentos.Designer.cs` | **Nuevo** |
| `Migrations/AppDBContextModelSnapshot.cs` | Modificado |

**Total: 7 archivos modificados · 7 archivos nuevos**
