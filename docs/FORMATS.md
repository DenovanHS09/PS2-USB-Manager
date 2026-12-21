# Formatos y compatibilidad OPL

Este documento distingue los campos confirmados en el código fuente público de OPL de los detalles que todavía requieren vectores independientes y pruebas con dispositivos reales. La lectura implementada es de solo lectura; no autoriza todavía la escritura ni reparación del índice.

## ISO de PlayStation 2

La inspección busca el descriptor primario de volumen ISO9660 y SYSTEM.CNF para identificar BOOT2 y extraer el identificador del juego. Se validan límites de sectores, tamaños de directorio y rutas antes de leer. Nunca se confía en offsets procedentes de una ISO sin comprobarlos.

## USBExtreme / ul.cfg

El código fuente de Open PS2 Loader define cada entrada USBExtreme_game_entry_t como una estructura de **64 bytes**. El instalador de PC incluido en OPL representa los mismos primeros campos como nombre de 32 bytes, campo image de 15 bytes, cantidad de partes y medio, seguidos de relleno. La interpretación compatible es:

| Offset | Longitud | Campo | Interpretación |
|---:|---:|---|---|
| 0 | 32 | name | Nombre del juego; matriz ASCII fija, no requiere terminador NUL |
| 32 | 3 | magic | Firma literal ul. |
| 35 | 12 | startup | Identificador/arranque, por ejemplo SLUS_209.84 |
| 47 | 1 | parts | Cantidad de partes del juego |
| 48 | 1 | media | 0x12 = CD; 0x14 = DVD |
| 49 | 4 | reservado | OPL lo documenta como cero |
| 53 | 1 | Byte08 | Valor habitual 0x08 |
| 54 | 10 | reservado | OPL lo documenta como cero |

Los registros se concatenan sin cabecera global: el tamaño debe ser múltiplo de 64. Un resto final de 1–63 bytes se informa como cola truncada, no se interpreta como otro registro. La implementación conserva advertencias de bytes reservados no canónicos sin invalidar automáticamente el registro, porque pueden existir variantes históricas.

### Archivos de partes

El patrón documentado en el código de OPL es ul.{CRC32-8HEX}.{STARTUP}.{PART}. OPL genera las rutas con el checksum del nombre del juego, el identificador de arranque y un índice de parte hexadecimal de dos dígitos. El instalador de PC iso2opl crea partes de hasta **1 GiB** y escribe los registros ul.cfg con medio 0x12 o 0x14.

**Checksum confirmado:** USBA_crc32 usa una tabla MSB-first con polinomio 0x04C11DB7, tabla invertida y una condición de desplazamiento no equivalente al CRC-32 convencional. El cálculo procesa el terminador NUL del nombre. Se han contrastado vectores dorados con una compilación GCC de la función C upstream, incluyendo un nombre de exactamente 32 caracteres. UsbAdvanceChecksum implementa el algoritmo de forma independiente y genera ul.{CRC8}.{STARTUP}.{PART} con checksum hexadecimal mayúsculo e índice hexadecimal minúsculo.\n\n**Pendiente de cierre:** comprobar con muestras reales de USBUtil/OPL la secuencia física de partes, variantes de nombre, archivos ausentes, duplicados y tamaños. La generación de nombres ya está cubierta por vectores sintéticos, pero no se habilita la escritura.

### Seguridad de lectura

UsbExtremeConfigReader analiza registros de 64 bytes sin abrir el archivo para escritura. Comprueba firma, nombre, identificador de arranque, cantidad de partes y tipo de medio; informa bytes finales truncados y advertencias del relleno reservado. El checksum y la convención de nombre pueden calcularse de forma aislada, pero el diagnóstico todavía no valida los archivos físicos de partes ni modifica ul.cfg.

No se escribirá ni reparará ul.cfg en una unidad real hasta disponer de:
- vectores binarios publicados y reproducibles;
- comparación adicional del checksum y los nombres con muestras reales de USBUtil/OPL;
- pruebas de ida y vuelta con muestras de OPL/USBUtil;
- pruebas de entradas truncadas, duplicadas y malformadas;
- verificación de compatibilidad con versiones objetivo de OPL.

## Preparación previa de instalación

La aplicación puede comprobar en modo de solo lectura que la ISO supera la inspección ISO9660, que la carpeta de destino existe, que la unidad está disponible, que el sistema de archivos es FAT32 y que el espacio libre bruto alcanza el tamaño de la ISO. Esta comprobación no reserva espacio, no crea carpetas y no garantiza que la instalación vaya a caber después de dividir archivos o crear índices. La escritura permanece bloqueada.

## FAT32 y archivos grandes

FAT32 limita el tamaño individual de archivo a menos de 4 GiB. El instalador iso2opl incluido en el repositorio OPL divide la ISO en fragmentos de hasta 1 GiB. No basta con dividir un archivo en fragmentos arbitrarios: deben coincidir los nombres, el orden, el tamaño y el recuento declarado en ul.cfg.

## Integridad

Cada operación futura deberá registrar tamaño, fecha y hash de origen/destino cuando sea razonable. Los hashes ayudan a detectar corrupción, pero no sustituyen la validación estructural de ISO9660, ul.cfg o los archivos de partes.

## Referencias técnicas

- Open PS2 Loader, include/supportbase.h: estructura USBExtreme_game_entry_t y offsets/campos.
- Open PS2 Loader, src/supportbase.c: lectura de ul.cfg, reconstrucción del índice y generación de rutas de partes.
- Open PS2 Loader, pc/iso2opl/src/iso2opl.h y iso2opl.c: registro de 64 bytes, valores de medio y división de imágenes.
- Open PS2 Loader, pc/opl2iso/src/opl2iso.c: lectura de registros y reconstrucción de nombres de partes.
- Documentación oficial: https://github.com/ps2homebrew/Open-PS2-Loader/wiki/usb-mode
- Guía de usuario OPL: https://www.ps2homebrew.org/Open-PS2-Loader-User-Guide/usb-mode.html

Las fuentes de OPL mantienen sus propias licencias. Esta implementación en C# se escribe independientemente a partir del formato documentado; no copia código fuente de OPL.
