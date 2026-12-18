# UGS Cloud Save + Tienda: documentación del código

Consigna del final: *"Elementos para comprar en la tienda, donde se gaste currency obtenido tras ganar el nivel. Los elementos deben tener alguna implicancia en el juego. La currency tiene que poder ser gastada y guardada a través de algún sistema de persistencia (PlayerPrefs / Json / UGS Cloud Save)."*

Este documento describe el código agregado para cumplirla. Se eligió **UGS Cloud Save** (parte de Unity Gaming Services, el mismo proyecto de Unity Cloud que ya usa Remote Config) con una **copia local en JSON** como respaldo sin conexión.

> Estado: el código compila contra los DLL reales de Unity 6000.4.9f1 y del paquete (0 errores, 0 advertencias), pero **todavía no se probó en Unity**. La sección 9 tiene el checklist para hacerlo.

---

## 1. Resumen funcional

| Qué | Cómo |
|---|---|
| Ganar currency | Al ganar un nivel (sobrevivir el tiempo) se suman **100 monedas**. |
| Gastar currency | Pantalla **Store** del menú principal, con 3 ítems. |
| Guardar | Cada cambio se escribe en un archivo local y se sube a Cloud Save. Al abrir el menú se baja lo guardado en la nube. |
| Implicancia en el juego | Una skin (cosmético) y dos power-ups permanentes que cambian la vida y el daño. |

Catálogo (en `ShopCatalog.cs`):

| Id | Nombre | Precio | Tipo | Efecto |
|---|---|---|---|---|
| `skin_crimson` | Crimson Paint | 150 | Skin | Tiñe el tanque del jugador de rojo carmesí. Se puede equipar y quitar. |
| `powerup_armor` | Reinforced Armor | 200 | Power-up | +50% de vida máxima en cada parte del tanque (cuerpo, cabeza, torreta y orugas), incluidas las barras del HUD. |
| `powerup_turret_damage` | Heavy Rounds | 300 | Power-up | +50% de daño en las balas de la torreta del jugador. |

---

## 2. Requisitos

- Paquete `com.unity.services.cloudsave` **3.4.2** (instalado desde Package Manager). `com.unity.services.core` y `com.unity.services.authentication` ya estaban como dependencias de Remote Config.
- Proyecto vinculado a Unity Cloud (ya lo está, porque Remote Config funciona).
- **No hay que crear claves en el dashboard**: la clave `playerData` se crea sola la primera vez que se guarda.
- Los datos de cada jugador se pueden ver en el dashboard de Unity Cloud, en la sección de Cloud Save, para comprobar que el guardado llegó.

---

## 3. Arquitectura

```
                         ┌──────────────────────────┐
                         │  UnityServicesBootstrap  │  Initialize + login anónimo (una sola vez)
                         └───────▲──────────▲───────┘
                                 │          │
                     ┌───────────┘          └────────────┐
              GameConfig (Remote Config)            SaveService (Cloud Save)
                                                          │   ▲
                         memoria (PlayerSaveData) ◄───────┤   │ revisión más alta gana
                         archivo local playerData.json ◄──┤   │
                         Cloud Save, clave "playerData" ◄─┘───┘
                                  ▲
   LevelTimer ──(victoria: +100)──┤
   StoreScreen ──(comprar/equipar)┤
   ShopEffects ──(lee: vida, daño, skin)──► Player, UIManager, CommonTurretBullet
```

Reglas de diseño:

1. **La memoria es la fuente de verdad en el juego.** Leer monedas o ítems nunca espera a la red.
2. **El archivo local se lee de forma síncrona la primera vez que alguien pide `SaveService.Data`.** Así los efectos de los ítems (vida, daño, skin) funcionan aunque la nube todavía no haya respondido, incluso al abrir `SandBox` directo desde el editor.
3. **Guardar nunca bloquea la UI.** Cada cambio actualiza memoria y archivo al instante, avisa a la UI y sube a la nube en segundo plano.
4. **Sin conexión no se pierde nada.** Si la subida falla, queda la copia local con la revisión más alta, y se sube en la próxima carga o en el próximo cambio.

---

## 4. Archivos

### Nuevos

| Archivo | Rol |
|---|---|
| `Assets/Scripts/Shop/UnityServicesBootstrap.cs` | Initialize de Unity Services + login anónimo, compartido. |
| `Assets/Scripts/Shop/PlayerSaveData.cs` | Datos que se guardan. |
| `Assets/Scripts/Shop/ShopCatalog.cs` | `ShopItem`, `ShopItemType` y el catálogo. |
| `Assets/Scripts/Shop/SaveService.cs` | Guardado: memoria + archivo local + Cloud Save. |
| `Assets/Scripts/Shop/ShopEffects.cs` | Efectos de los ítems en el juego. |
| `Assets/Scripts/UI/GUI/Screens/StoreScreen.cs` | Pantalla Store del menú. |
| `Assets/Scripts/UI/GUI/Screens/StoreScreen.cs.meta` | GUID fijo, porque la escena `MainMenu` ya lo referencia. |

### Modificados

| Archivo | Cambio |
|---|---|
| `GameConfig.cs` | `LoadAsync` llama a `UnityServicesBootstrap.EnsureSignedInAsync()` en vez de inicializar y loguearse por su cuenta. Se quitaron dos `using` que quedaron sin uso. |
| `LevelTimer.cs` | `OnVictory` suma `ShopCatalog.VictoryReward` con `SaveService.AddCurrencyAsync` y agrega "+100 coins" al texto de victoria. |
| `Player.cs` | `Awake`: `ShopEffects.ApplySkin(transform)`. `Start`: las 5 vidas máximas se multiplican por `ShopEffects.HealthMultiplier`. |
| `UIManager.cs` | Las barras de vida del HUD se inicializan con el mismo multiplicador, para que no se vacíen antes de que el tanque muera. |
| `CommonTurretBullet.cs` | `Damage` de la torreta del jugador = `GameConfig.TurretBulletDamage * ShopEffects.TurretDamageMultiplier`. La bala del soldado no cambia. |
| `MainMenuScreen.cs` | `Start` llama a `SaveService.EnsureLoadedAsync()` para adelantar el login y la carga. |
| `Scenes/MainMenu.unity` | El objeto `Store` pasó de `SettingsScreen` (provisorio) a `StoreScreen`, y su `BackButton` apunta a `StoreScreen.BackToMainManu`. Son 3 líneas. |

---

## 5. Detalle por clase

### `UnityServicesBootstrap`

```csharp
public static Task EnsureSignedInAsync()
```

Hace `UnityServices.InitializeAsync()` y, si no hay sesión, `SignInAnonymouslyAsync()`. Guarda la tarea: todos los llamadores esperan la misma. Se vuelve a ejecutar si la anterior falló o si la sesión se cerró. Si falla, la excepción llega a quien hizo `await` (en `GameConfig` la captura `LevelManager`, en `SaveService` se captura adentro).

### `PlayerSaveData`

Clase `[Serializable]` que se convierte a JSON con `JsonUtility`:

| Campo | Significado |
|---|---|
| `revision` | Contador que sube en cada cambio. Decide qué copia es más nueva. |
| `currency` | Monedas. |
| `ownedItems` | Ids de ítems comprados. |
| `equippedSkin` | Id de la skin puesta, o vacío. |

Ejemplo del JSON guardado:

```json
{"revision":4,"currency":50,"ownedItems":["skin_crimson"],"equippedSkin":"skin_crimson"}
```

### `ShopCatalog`

- `VictoryReward = 100`, `ArmorHealthMultiplier = 1.5`, `TurretDamageMultiplier = 1.5`.
- `Items`: lista de solo lectura con los 3 `ShopItem` (id, nombre, descripción, precio, tipo y color de skin).
- `TryGet(id, out item)`: busca un ítem por id.

### `SaveService` (estático)

Propiedades y eventos:

| Miembro | Descripción |
|---|---|
| `Data` | Copia en memoria. La primera vez lee el archivo local. |
| `Currency`, `EquippedSkin`, `IsOwned(id)` | Atajos de lectura. |
| `CloudSynced` | `true` si ya se hizo la carga desde la nube en esta sesión. |
| `event Changed` | Se dispara en cada cambio, incluso si vino de la nube. La Store lo usa para refrescarse. |

Operaciones:

| Método | Qué hace |
|---|---|
| `EnsureLoadedAsync()` | Login + baja el guardado de la nube y lo combina con el local. **No lanza excepciones**: sin conexión deja la copia local y reintenta en la próxima llamada. |
| `AddCurrencyAsync(int)` | Suma monedas y guarda. |
| `TryPurchaseAsync(id)` | Compra si el ítem existe, no se tiene y alcanzan las monedas. Las skins se equipan al comprarlas. Devuelve `false` si no se pudo. |
| `SetEquippedSkinAsync(id)` | Equipa una skin comprada. Con id vacío la quita. |

Sincronización:

- **Cada cambio** (`Commit`): `revision++`, escribe `playerData.json`, dispara `Changed` y sube a Cloud Save sin esperar la respuesta.
- **Cargar de la nube**: si la nube tiene `revision` mayor, se adopta y se copia al archivo local. Si la local tiene mayor, se sube. Si son iguales, no se hace nada.
- **Subidas serializadas**: si llegan cambios mientras hay una subida en curso, se repite con el último estado en lugar de lanzar varias a la vez (evita que una respuesta tardía deje un estado viejo en la nube).
- **Operaciones durante una carga en curso**: esperan a que termine para no ser pisadas por lo que llegue de la nube.

API de Cloud Save usada (v3.4.2):

```csharp
await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { "playerData", json } });
Dictionary<string, Item> result = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { "playerData" });
string json = result["playerData"].Value.GetAs<string>();
```

El JSON completo se guarda como un solo valor de texto bajo la clave `playerData`.

### `ShopEffects` (estático)

| Miembro | Descripción |
|---|---|
| `HealthMultiplier` | `1.5` si se compró Reinforced Armor, `1` si no. |
| `TurretDamageMultiplier` | `1.5` si se compró Heavy Rounds, `1` si no. |
| `ApplySkin(Transform)` | Si hay una skin equipada, tiñe todos los `MeshRenderer` y `SkinnedMeshRenderer` del tanque con un `MaterialPropertyBlock` por material (mezcla 70% el color de la skin con el original). No crea copias de materiales ni modifica assets. Usa `_BaseColor` (URP) o `_Color`. |

### `StoreScreen : Screen`

- Es la pantalla `Store` del menú. Hereda de `Screen`, así que conserva `screenName`, `otherScreens`, `nextScreen` y `backScreen`; la escena no pierde esos datos.
- **La UI se arma por código** la primera vez que se activa (`OnEnable`): título, saldo, una fila por ítem de `ShopCatalog` (nombre y descripción, precio, botón) y una línea de estado. Copia la fuente, el material de texto y el sprite del `BackButton` que ya está en la escena, así que se ve con el mismo estilo y no hay nada que cablear en el Inspector.
- El panel ocupa la franja central (anclas 0.1–0.78 en X, 0.2–0.95 en Y) para no tapar el `BackButton`, que está abajo a la derecha.
- Estados del botón: **Buy** (activo solo si alcanza el saldo), **Equip / Unequip** para una skin comprada, **Active** (inactivo) para un power-up comprado.
- Se suscribe a `SaveService.Changed` en `OnEnable` y se desuscribe en `OnDisable`. Al abrirse pide `EnsureLoadedAsync()` y, si la nube no responde, muestra *"Cloud Save unavailable. Your progress is kept on this device."*
- `BackToMainManu()`: vuelve a la pantalla anterior (mismo patrón que `SettingsScreen`).

---

## 6. Flujos

**Abrir el juego**
1. `MainMenuScreen.Start` llama a `SaveService.EnsureLoadedAsync()`.
2. Login anónimo, se baja `playerData` y se combina con el archivo local por revisión.

**Ganar un nivel**
1. `LevelTimer.OnVictory` muestra la pantalla de victoria con "+100 coins" y llama a `AddCurrencyAsync(100)`.
2. Se actualiza memoria, archivo local y, en segundo plano, Cloud Save.

**Comprar**
1. El botón llama a `TryPurchaseAsync(id)`.
2. Descuenta el precio, agrega el id a `ownedItems` (y equipa si es skin), `revision++`, guarda y dispara `Changed`.
3. La Store se refresca al instante y muestra el mensaje de estado.

**Jugar con lo comprado**
- Al crearse, `Player` aplica la skin y multiplica sus vidas máximas; `UIManager` hace lo mismo con las barras; cada bala de torreta multiplica su daño. Todo lee de `SaveService` en memoria.

**Sin conexión**
- Todo funciona con memoria y archivo local; la consola muestra una advertencia de Cloud Save y el cambio se sube cuando vuelva la conexión.

---

## 7. Cómo agregar un ítem nuevo

1. En `ShopCatalog.cs`: una constante de id y una línea nueva en `_items`.
2. Si es un power-up, agregar su efecto en `ShopEffects.cs` (una propiedad como `HealthMultiplier`) y usarlo donde corresponda en el juego.
3. La Store lo muestra sola, sin tocar la escena.

---

## 8. Dónde quedan los datos

- **Archivo local:** `%USERPROFILE%\AppData\LocalLow\DefaultCompany\CHIBI TANK MAYHEM\playerData.json` (es `Application.persistentDataPath`).
- **Nube:** Cloud Save → datos del jugador, clave `playerData`. El jugador es el usuario anónimo de Unity Authentication; su sesión se recuerda en el dispositivo.

---

## 9. Checklist de prueba en Unity

1. Abrir `MainMenu` (Unity va a recargar la escena porque cambió en disco) y dar Play. En la consola no debería aparecer ninguna advertencia de `SaveService` si hay internet.
2. Entrar a **Store**: se ve el título, `Coins: 0` y 3 filas. Con 0 monedas todos los **Buy** están deshabilitados.
3. Jugar `SandBox` hasta ganar (o bajar `levelDuration` en Remote Config para probar rápido). La pantalla de victoria debe mostrar "+100 coins". Volver al menú: `Coins: 100`.
4. Cuando alcance, comprar **Crimson Paint** (150) y entrar a `SandBox`: el tanque se ve tintado. En la Store, **Unequip** y **Equip** deben alternar la skin.
5. Comprar **Reinforced Armor**: las barras de vida del HUD siguen llenas y el tanque aguanta 50% más.
6. Comprar **Heavy Rounds**: los enemigos mueren más rápido con la torreta.
7. **Persistencia:** cerrar el Play y volver a abrirlo; las monedas y los ítems siguen.
8. **Nube:** en el dashboard de Cloud Save aparece `playerData` con el JSON del jugador.
9. **Sin conexión:** desactivar la red, comprar algo, reconectar y reabrir el juego; el cambio debe terminar en la nube.

**Para probar sin jugar muchas partidas:** cambiar temporalmente `VictoryReward` en `ShopCatalog.cs` a un número alto. Si se edita `playerData.json` a mano, hay que subir `revision` por encima de la de la nube; si no, la nube gana.

**Para empezar de cero:** borrar `playerData.json` **y** el valor `playerData` en el dashboard de Cloud Save. Si se borra solo el archivo, la nube lo vuelve a traer.

---

## 10. Limitaciones conocidas

- **El login es anónimo**: la cuenta queda atada al dispositivo. Si se reinstala el juego o se borran los datos del dispositivo, se crea un jugador nuevo y se pierde la currency. Para llevarla entre dispositivos habría que vincular una cuenta real (por ejemplo Unity Player Accounts).
- **La skin tiñe todo el tanque** (casco, torreta y orugas). Si se prefiere teñir solo el casco, hay que filtrar los renderers en `ShopEffects.ApplySkin`.
- **El tanque toma los multiplicadores al crearse.** Comprar algo no afecta una partida ya empezada, pero la compra se hace en el menú, así que no es un caso real.
- **Conflictos entre dispositivos:** gana la copia con más revisiones, no se fusionan cambios. Para esta consigna alcanza.
- **La UI de la tienda está en inglés** para coincidir con el resto de los textos del juego.
