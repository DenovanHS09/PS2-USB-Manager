# Inspección inicial de unidades extraíbles

## Qué hace esta etapa

- Enumera volúmenes que Windows clasifica como `DriveType.Removable`.
- Lee letra/ruta, etiqueta, sistema de archivos y capacidad disponible cuando el volumen está listo.
- Identifica FAT32 como el formato esperado para el flujo USB estándar de OPL.
- Informa de otros formatos como no validados; no intenta convertirlos ni repararlos.
- Tolera medios no listos y errores de acceso individuales sin detener el inventario completo.

## Límites conocidos

La API `DriveInfo` enumera volúmenes lógicos, no dispositivos USB físicos. Algunos discos externos USB se presentan a Windows como discos fijos y no aparecen en esta primera lista. Tampoco se deduce que cualquier unidad FAT32 sea segura o esté preparada para OPL: todavía faltan validaciones de estructura, espacio y archivos.

## Seguridad

Esta etapa es estrictamente de solo lectura. No crea carpetas, no escribe archivos, no bloquea ni expulsa unidades, no cambia particiones, no formatea y no modifica `ul.cfg`. No se implementa escritura de índices hasta disponer de una especificación contrastada y vectores de prueba independientes.

## Próxima ampliación

Añadir identificación física de dispositivos USB y asociación con volúmenes lógicos (incluidos discos USB presentados como fijos), además de un diagnóstico no destructivo de estructura OPL. Cualquier preparación o modificación futura requerirá vista previa, copia de seguridad y confirmación explícita.
