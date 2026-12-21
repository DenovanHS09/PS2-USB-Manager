# Inspección de dispositivos USB y volúmenes

## Inventario lógico inicial

La pestaña **Unidades extraíbles** enumera volúmenes que Windows clasifica como `DriveType.Removable` y muestra formato, etiqueta y capacidad cuando están listos.

## Detección física ampliada

La pestaña **Dispositivos USB** consulta `Win32_DiskDrive` mediante WMI y reconoce dispositivos cuyo tipo de interfaz es USB o cuyo identificador Plug and Play comienza por USB. Esto permite incluir discos externos que Windows presenta como unidades fijas, además de memorias USB tradicionales.

Para cada disco se muestra modelo, identificador físico, capacidad y letras de volumen asociadas mediante las relaciones WMI de disco, partición y volumen. La asociación puede no estar disponible por permisos, controladores o particularidades del dispositivo; en ese caso el disco sigue apareciendo y se informa que no tiene un volumen lógico asociado.

## Límites

- El inventario depende de que Windows y el controlador expongan correctamente los metadatos WMI.
- Algunos puentes USB pueden ocultar el identificador USB o presentar topologías no estándar.
- La asociación de volúmenes no demuestra que la unidad esté preparada para OPL.
- FAT32 es el formato esperado para el flujo USB estándar, pero por sí solo no valida la estructura OPL.
- No se inspeccionan todavía las carpetas ni los archivos internos de OPL.

## Seguridad

La consulta WMI es de solo lectura. No se abren dispositivos físicos para escritura, no se crean archivos, no se bloquean ni expulsan unidades, no se cambian particiones, no se formatea y no se modifica `ul.cfg`. La extracción explícita de archivos ISO sigue siendo la única operación que escribe datos, y su destino lo elige el usuario.

## Próximo paso

Añadir diagnóstico de estructura OPL sin modificar el contenido: detección de archivos y carpetas esperados, verificación de consistencia y reporte de problemas. No se implementará escritura de `ul.cfg` hasta contrastar su formato con especificaciones y vectores de prueba fiables.

## Diagnóstico de estructura OPL

La pestaña **Diagnóstico OPL** permite seleccionar una raíz de unidad o carpeta y comprobar, en modo de solo lectura:

- Presencia de los directorios conocidos CD, DVD, ART, CFG, CHT, LNG, THM y VMC. CD/DVD se señalan como categorías principales; los demás se muestran como opcionales.
- Presencia y tamaño de `ul.cfg`, sin interpretar sus bytes.
- Detección de archivos cuyo nombre comienza por `ul.`, sin asumir la estructura interna ni la secuencia de partes.
- Validación ISO9660 de archivos `.iso` encontrados directamente dentro de CD y DVD, incluyendo la extracción del identificador BOOT2 cuando está disponible.

El diagnóstico no recorre subdirectorios de forma recursiva, no lee ni repara el índice `ul.cfg`, no verifica el contenido de las partes USBExtreme y no crea, elimina ni modifica archivos. La presencia de carpetas o nombres esperados no equivale a certificar compatibilidad total con OPL.
\n\n## Exportación de informes\n\nDespués de ejecutar el diagnóstico OPL, el botón **Exportar informe CSV…** guarda los resultados mostrados en la lista. El archivo contiene categoría, elemento, estado y detalle de cada hallazgo; usa codificación UTF-8 con BOM para facilitar su apertura en hojas de cálculo. La exportación solo lee el informe ya generado y no vuelve a acceder ni modifica la unidad inspeccionada.\n
## Catálogo de juegos

La pestaña **Biblioteca de juegos** examina las imágenes `.iso` ubicadas directamente en las carpetas `CD` y `DVD`. Para cada archivo muestra nombre, categoría, tamaño, etiqueta ISO9660, identificador BOOT2 cuando puede extraerse y estado de lectura. La búsqueda cubre nombre, ruta, ID y etiqueta; los filtros separan CD/DVD, ISO válidas, errores y duplicados. El catálogo se mantiene en memoria durante la sesión y puede exportarse a CSV UTF-8 con BOM. No se inventan títulos comerciales, región ni compatibilidad OPL, y no se escriben metadatos en la unidad.
