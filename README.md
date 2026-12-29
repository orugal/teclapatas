<div align="center">

# 🐾 Teclapatas

**Un gatico (o un perrito) que vive en tu escritorio y teclea contigo, a tu misma velocidad.**

![Teclapatas tecleando](docs/demo.gif)

### [⬇️ Descargar para Windows](https://github.com/orugal/teclapatas/releases/latest/download/Teclapatas.exe)

Gratis · Windows 10 y 11 · Sin instalación · Código abierto

[Cómo descargarlo](#-cómo-descargarlo) · [¿Es seguro?](#-es-seguro) · [Invítame un café](#-invítame-un-café) · [English](#-english)

</div>

## ✨ Qué hace

![Reacciones: escribe, se concentra, juega, recibe caricias y duerme](docs/reacciones.png)

- **Teclea contigo.** Cada tecla que pulsas es un golpe de pata, en cualquier programa.
- **Usa el mouse.** Si lo mueves, la pata derecha se va al mouse. Si juegas, queda una pata en cada uno. ¿Eres zurdo? Activa el **modo zurdo** en el menú.
- **Juega con mando.** Si usas solo el mando, lo agarra con las dos patas: se mueve con tus palancas, aprieta los gatillos y prende una luz del color de cada botón. Funciona con mandos de Xbox y con la mayoría de los demás que reconoce Windows.
- **Vive la partida.** Si la cosa se pone intensa, hace caras: grita, aprieta los dientes y cierra los ojos.
- **Habla contigo.** Mueve la boca cuando hablas por el micrófono, ideal para directos. Se activa en el menú, en **Mover la boca con el micrófono**, donde también eliges cuál usar.
- **Cuida tus baterías.** Muestra la carga del mouse, el teclado y el mando inalámbricos cuando Windows la informa, y avisa si queda poca.
- **Tiene su genio.** Se concentra si vas rápido, te sigue con la mirada y se duerme si no haces nada.
- **Lleva la cuenta** de cuántas teclas pulsaste hoy.

## 🎨 Elige la tuya

![Cinco gatos y cinco perros](docs/personajes.png)

![Teclados y audífonos](docs/accesorios.png)

![Colores del mando](docs/mandos.png)

¿No te decides? El dado 🎲 **Look al azar** escoge por ti.

Haz **clic derecho** sobre la mascota para cambiar todo (también el color del mando), y arrástrala para moverla de sitio:

![Menú de opciones](docs/menu.png)

<details>
<summary>¿No ves la batería de tu mouse o teclado?</summary>

Funciona con aparatos **Bluetooth** que informan su carga a Windows. Los que usan su propio receptor USB (2,4 GHz) casi nunca la comparten, así que la mascota no muestra nada. En los mandos de Xbox el nivel es aproximado: baja, media o llena.

</details>

<details>
<summary>¿No mueve la boca cuando hablas?</summary>

Solo funciona mientras **otro programa esté usando el micrófono**, como el juego, Discord o el del directo. Revisa también que en el menú esté elegido el mismo micrófono que usa ese programa.

</details>

## 📥 Cómo descargarlo

No necesitas cuenta de GitHub ni saber de programación.

### 1. Baja el archivo

Usa el [enlace de descarga directa](https://github.com/orugal/teclapatas/releases/latest/download/Teclapatas.exe), o entra a [Releases](https://github.com/orugal/teclapatas/releases/latest) y haz clic en **Teclapatas.exe**.

![Paso 1: clic en Teclapatas.exe](docs/paso-1.png)

> Si el navegador avisa que el archivo "no se suele descargar", abre el menú **···** de la descarga y elige **Conservar**.

### 2. Ábrelo

Haz doble clic en el archivo. La primera vez, Windows puede mostrar un aviso azul: elige **Más información** y luego **Ejecutar de todas formas**.

![Paso 2: Más información y luego Ejecutar de todas formas](docs/paso-2.png)

Ese aviso significa que Windows todavía no conoce el programa, no que haya encontrado un virus. Sale porque Teclapatas no tiene firma digital, que es de pago. Si tu antivirus sí dice que encontró una amenaza, no lo abras y [avísame aquí](https://github.com/orugal/teclapatas/issues).

### 3. ¡Listo!

La mascota aparece abajo a la derecha. Escribe algo y mira qué pasa.

*Las imágenes de los pasos son ilustraciones; lo que ves en tu pantalla puede variar un poco.*

## 🔒 ¿Es seguro?

Es normal desconfiar de un programa que reacciona a tu teclado. Teclapatas **no es un virus, no te rastrea y no guarda lo que escribes**. No tienes que creerme: todo el código está en esta página.

| Pregunta | Respuesta | Dónde comprobarlo |
| --- | --- | --- |
| ¿Guarda lo que escribo? | **No.** Solo mira de qué lado está la tecla, para mover esa pata, e ignora la repetición si la dejas presionada. Después la olvida. | [`InputListener.cs`](src/InputListener.cs) |
| ¿Y el mouse y el mando? | Solo mira cuánto se mueven y qué botones presionas, para imitarlos. Tampoco los guarda. | [`InputListener.cs`](src/InputListener.cs) y [`GamepadReader.cs`](src/GamepadReader.cs) |
| ¿Escucha mi micrófono? | **No.** Si activas la opción, solo le pregunta a Windows qué tan fuerte suena: un número, sin audio. Viene apagada. | [`VoiceMeter.cs`](src/VoiceMeter.cs) |
| ¿Qué más revisa? | La batería de tus aparatos, preguntándole a Windows. Puedes apagarlo en el menú. | [`BatteryReader.cs`](src/BatteryReader.cs) |
| ¿Envía datos por internet? | **No.** No tiene código de red. Solo abre tu navegador si haces clic en GitHub o en donar. | [Carpeta `src`](src) |
| ¿Me rastrea? | **No.** Sin cuentas, anuncios ni estadísticas de uso. | [Carpeta `src`](src) |
| ¿Qué guarda en mi PC? | Tus preferencias y **cuántas** teclas pulsaste, nunca cuáles. | [`Settings.cs`](src/Settings.cs) |
| ¿Se mete en Windows? | **No.** No pide permisos de administrador. Solo inicia con Windows si tú lo activas. | [`Settings.cs`](src/Settings.cs) |
| ¿Se ve lo que escribo en un stream? | **No.** La tecla que se ilumina en el dibujo es al azar. | [`PetAnimator.cs`](src/PetAnimator.cs) |

**Si quieres verificarlo por tu cuenta:**

- **Analízalo** antes de abrirlo en [VirusTotal](https://www.virustotal.com), que lo revisa con muchos antivirus a la vez.
- **Comprueba que nadie lo alteró.** Cada versión trae su huella en `SHA256.txt`. Compárala con la de tu archivo en PowerShell: `Get-FileHash .\Teclapatas.exe`
- **Compílalo tú.** El `.exe` publicado lo compilé yo con el código de esta página. Si prefieres no usarlo, haz el tuyo: baja el código (**Code → Download ZIP**), descomprímelo y abre `build.bat`. Usa el compilador que ya trae Windows, así que no instalas nada. Tu archivo hará lo mismo, aunque su huella será distinta porque lo compiló otro equipo.

Descárgalo solo desde esta página. No respondo por copias subidas a otros sitios.

## ☕ Invítame un café

![¿Me invitas un café?](docs/apoyo.png)

Si quieres apoyar mi trabajo, puedes invitarme un café con una donación:

<div align="center">

| ☕ Un tinto | 🍰 Café con torta | 💛 A voluntad |
| :---: | :---: | :---: |
| **1 dólar** | **5 dólares** | **Lo que quieras** |
| [Donar US$1](https://paypal.me/orugal/1USD) | [Donar US$5](https://paypal.me/orugal/5USD) | [Elegir monto](https://paypal.me/orugal) |

</div>

- 🇨🇴 **Desde Colombia:** por Bre-B, desde la app de tu banco, a la llave **`@CJI849`** a nombre de Farez Prieto. Antes de enviar, confirma que salga ese nombre.
- 🌎 **Desde cualquier otro país:** por PayPal, con los enlaces de arriba.

Donar es opcional y no desbloquea nada: todo está disponible para todos. También ayudas dejando una ⭐ en el repositorio o compartiéndolo.

## 🗑️ Cómo quitarlo

1. Si activaste **Iniciar con Windows**, desmárcalo en el menú.
2. Clic derecho en la mascota → **Salir**.
3. Borra `Teclapatas.exe` y, si quieres, la carpeta `%AppData%\Teclapatas`.

## 🛠️ Para desarrolladores

Está hecho en C# y dibujado con vectores, sin dependencias externas. Para compilarlo, ejecuta `build.bat`; el resultado queda en `bin\Teclapatas.exe`.

<details>
<summary>Qué hay en cada archivo</summary>

| Archivo | Contenido |
| --- | --- |
| `src/Config.cs` | Versión y enlaces |
| `src/Coats.cs` | Pelajes: agrega una línea y aparece en el menú |
| `src/Keyboards.cs` | Teclados, mouse y alfombrillas |
| `src/Pads.cs` | Colores del mando |
| `src/InputListener.cs` | Lectura del teclado y el mouse |
| `src/GamepadReader.cs` | Lectura del mando |
| `src/BatteryReader.cs` | Batería de los aparatos inalámbricos |
| `src/VoiceMeter.cs` | Volumen del micrófono, para mover la boca |
| `src/PetAnimator.cs` | Movimiento y estados de ánimo |
| `src/PetRenderer.cs` | Dibujo |
| `src/PetWindow.cs` | Ventana y menú |
| `tools/Preview.cs` | Genera los dibujos de esta página |

</details>

¿Tienes una idea o encontraste un error? [Cuéntamelo aquí](https://github.com/orugal/teclapatas/issues).

## 🌐 English

Teclapatas is a free desktop cat (or dog) for Windows that types along with you grabs the mouse when you do, and picks up a gamepad when you play with one. [Download the `.exe`](https://github.com/orugal/teclapatas/releases/latest/download/Teclapatas.exe), open it and right-click the pet for options, including a left-handed mode. If Windows shows a blue notice, choose **More info → Run anyway**; it appears because the app is not digitally signed. It never stores or sends what you type and has no network code. If you enjoy it, you can [buy me a coffee](https://paypal.me/orugal).

## 📄 Licencia

[MIT](LICENSE) © 2026 [Farez Prieto](https://github.com/orugal)
