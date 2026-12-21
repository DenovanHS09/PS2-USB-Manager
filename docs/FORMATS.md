# Formatos y compatibilidad OPL

Este documento registra el estado de investigación; no equivale todavía a una especificación implementada ni garantiza compatibilidad con todas las versiones de OPL.

## ISO de PlayStation 2

La inspección inicial buscará el descriptor primario de volumen ISO9660 y el archivo SYSTEM.CNF para identificar la línea BOOT2 y extraer el identificador del juego. El lector debe validar límites de sectores, tamaños de directorio y rutas antes de leer; nunca debe confiar en offsets procedentes de una ISO sin comprobarlos.

## USBExtreme / ul.cfg

Las herramientas públicas consultadas describen un índice ul.cfg con registros binarios de 64 bytes y archivos de juego divididos en partes con nombres de la familia ul.*.XX. Los campos, el cálculo de CRC y las variantes CD/DVD se consideran **pendientes de especificación independiente** hasta contrastarlos con documentación de OPL y muestras sintéticas conocidas.

No se escribirá ni reparará ul.cfg en una unidad real hasta disponer de:

- especificación de cada byte y su significado;
- vectores de prueba publicados y reproducibles;
- pruebas de lectura/escritura y round-trip;
- pruebas de entradas truncadas, duplicadas y malformadas;
- verificación de compatibilidad con versiones de OPL objetivo.

## Preparación previa de instalación\n\nLa aplicación puede comprobar en modo de solo lectura que la ISO supera la inspección ISO9660, que la carpeta de destino existe, que la unidad está disponible, que el sistema de archivos es FAT32 y que el espacio libre bruto alcanza el tamaño de la ISO. Esta comprobación no reserva espacio, no crea carpetas y no garantiza que la instalación vaya a caber después de dividir archivos o crear índices. La escritura permanece bloqueada hasta validar la especificación completa de `ul.cfg` y las convenciones de nombres/partes.\n\n## FAT32 y archivos grandes

FAT32 limita el tamaño individual de archivo a menos de 4 GiB. El flujo USBExtreme divide imágenes en partes para evitar ese límite. La implementación deberá respetar los tamaños y convenciones exactos del formato; no basta con dividir un archivo en fragmentos arbitrarios.

## Integridad

Cada operación deberá registrar tamaño, fecha y hash de origen/destino cuando sea razonable. Los hashes ayudan a detectar corrupción, pero no sustituyen la validación estructural de ISO9660, ul.cfg o los archivos de partes.

## Referencias públicas

- [PS2 ISO Manager — descripción y formato USBExtreme/OPL](https://github.com/imadali120/PS2IsoManager)
- [Tihwin — herramienta OPL-compatible y licencia GPL-3.0-or-later](https://github.com/developersu/Tihwin)
- [Open PS2 Loader](https://github.com/ps2homebrew/Open-PS2-Loader)
