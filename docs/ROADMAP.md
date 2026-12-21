# Hoja de ruta

## Etapa 0 — Fundamentos

- [x] Crear repositorio y documentación base.
- [x] Registrar el análisis estático de USBUtil sin distribuir sus componentes.
- [ ] Establecer solución, proyectos y compilación de Windows.
- [ ] Configurar pruebas automatizadas y análisis de calidad.

## Etapa 1 — Núcleo OPL por USB

- [ ] Lector ISO9660 seguro y extracción de SYSTEM.CNF / BOOT2.
- [x] Lectura estructural de ul.cfg en modo solo lectura (registros de 64 bytes, campos, medios, cola truncada y advertencias).
- [x] Réplica de USBA_crc32 con vectores dorados, incluido nombre de 32 caracteres.\n- [ ] Verificación con muestras reales de nombres/secuencia de partes y variantes de herramientas.
- [x] Diagnóstico inicial de bibliotecas OPL, identificación BOOT2 y detección de nombres/IDs ISO duplicados (solo lectura).
- [ ] Instalación ISO a USBExtreme/OPL con división correcta, progreso y cancelación.
- [x] Comprobación previa de ISO, sistema de archivos y espacio libre (solo lectura; escritura bloqueada hasta validar ul.cfg y las partes).
- [ ] Renombrar y eliminar juegos con copia de seguridad del índice.
- [ ] Recuperación de operaciones interrumpidas.

## Etapa 2 — Administrador de biblioteca

- [x] Detección de unidades extraíbles y estado del sistema de archivos.
- [x] Inventario físico USB y asociación de volúmenes mediante WMI (solo lectura).
- [x] Diagnóstico inicial de estructura OPL en modo de solo lectura.
- [x] Catálogo local de ISO en CD/DVD con búsqueda, filtros, identificación BOOT2, detección de duplicados y exportación CSV (solo lectura).
- [ ] Metadatos enriquecidos y carátulas opcionales con fuentes verificadas.
- [x] Exportación CSV de informes de diagnóstico OPL.
- [ ] Copias de seguridad y restauración verificadas.

## Etapa 3 — Herramientas avanzadas

- [ ] Explorador ISO y extracción de archivos.
- [ ] Creación desde CD/DVD, si el hardware y los controladores lo permiten.
- [ ] Conversión de formatos con herramientas y licencias verificadas.
- [ ] Gestión de configuraciones y módulos externos aportados por el usuario.
- [ ] Base de compatibilidad propia con fuentes documentadas.

## Etapa 4 — Consolidación

- [ ] Pruebas de laboratorio con OPL y unidades FAT32 reales.
- [ ] Instalador, actualizaciones, firma y publicación de releases.
- [ ] Evaluar Android solo después de estabilizar Windows.

## Criterio de salida

No se marcará una etapa como terminada por tener una interfaz visual. Cada operación deberá contar con pruebas automatizadas, manejo de errores, documentación y validación práctica adecuada al riesgo.
