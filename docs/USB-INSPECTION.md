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
