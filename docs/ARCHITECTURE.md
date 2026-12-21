# Arquitectura inicial

## Decisión de plataforma

La primera entrega será una aplicación de escritorio para Windows. La base propuesta es C# y WPF sobre .NET Framework 4.8, con una capa de dominio independiente de la interfaz. Esta elección prioriza compatibilidad con equipos Windows que no necesariamente disponen de runtimes modernos. La compilación se automatizará en Windows mediante GitHub Actions.

La decisión se revisará con una prueba real de instalación y ejecución antes de fijar el instalador. No se promete compatibilidad con todas las ediciones antiguas de Windows hasta completar esas pruebas.

## Capas

1. **Presentación**: ventanas, navegación, accesibilidad, idioma y estados de progreso. No manipula directamente bytes de ISO ni archivos de la unidad.
2. **Aplicación**: casos de uso, validaciones, planificación, cancelación y coordinación de operaciones.
3. **Dominio**: modelos de juego, identificadores, biblioteca y reglas de formato.
4. **Infraestructura**: lectura ISO9660, sistema de archivos, detección de unidades, persistencia, hashes y registros.
5. **Pruebas**: muestras sintéticas, pruebas unitarias y pruebas de integración aisladas de unidades reales.

## Flujo seguro de escritura

1. Inspeccionar origen y destino sin modificarlos.
2. Validar espacio disponible, nombres, formato y colisiones.
3. Preparar archivos temporales en el destino o en un área controlada.
4. Escribir en bloques, informar progreso y permitir cancelación segura.
5. Verificar tamaños y contenido según el formato.
6. Crear copia del índice anterior.
7. Actualizar el índice mediante reemplazo atómico cuando el sistema de archivos lo permita.
8. Confirmar la operación y conservar un registro recuperable.

Un fallo antes del paso de confirmación no debe dejar una entrada de biblioteca que apunte a archivos incompletos. Nunca se alterará el ISO de origen.

## Límites

- La primera versión se concentra en OPL por USB.
- No se implementará formateo automático de unidades.
- No se incluirán descargas de juegos, BIOS ni contenido protegido.
- Los módulos ELF/IRX solo podrán gestionarse si el usuario aporta archivos legítimos y se documenta su licencia; no se redistribuirán por defecto.
- La versión Android queda fuera de la primera etapa y se evaluará después de estabilizar Windows.

## Referencias de diseño

Se estudiaron herramientas públicas existentes para identificar formatos y flujos: PS2 ISO Manager (imadali120) y Tihwin (developersu). Se utilizarán como referencias funcionales, no como código base. Tihwin declara GPL-3.0-or-later; no se copiarán ni adaptarán sus fuentes dentro de este proyecto MIT.
