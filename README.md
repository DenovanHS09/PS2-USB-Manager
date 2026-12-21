# PS2 USB Manager

Administrador independiente para preparar, inspeccionar y mantener bibliotecas de juegos de PlayStation 2 destinadas a Open PS2 Loader (OPL), con prioridad en unidades USB.

> Proyecto en desarrollo. Todavía no hay una versión funcional publicada.

## Objetivo

Crear una alternativa moderna a USBUtil, implementada desde cero y con operaciones verificables y recuperables. El proyecto no reutiliza código propietario de USBUtil ni distribuye juegos, BIOS, ejecutables antiguos o módulos de terceros sin autorización.

## Alcance inicial

- Windows como plataforma de desarrollo y primera versión.
- Interfaz en español, preparada para traducciones.
- Inspección de imágenes ISO y lectura de SYSTEM.CNF / identificadores de juego.
- Gestión validada de ul.cfg y formato USBExtreme/OPL.
- Instalación y división de imágenes para OPL, con progreso y cancelación segura.
- Exploración de unidades y diagnóstico de bibliotecas OPL en modo de solo lectura.
- Recuperación, verificación de integridad y registro de operaciones.
- Copias de seguridad antes de cambios destructivos.

Las funciones avanzadas —edición de ISO, creación desde CD/DVD, inyección de módulos y compatibilidad por juego— se incorporarán solo cuando exista una especificación técnica y una procedencia legal verificable para cada componente.

## Principios de seguridad

1. La imagen de origen nunca se modifica.
2. No reemplazar archivos finales hasta completar la escritura y verificación temporal.
3. Mantener copias de seguridad de los índices antes de modificarlos.
4. Detectar conflictos y archivos incompletos antes de reparar.
5. No formatear ni borrar unidades sin confirmación explícita.
6. No distribuir BIOS, juegos comerciales ni componentes propietarios.

## Estado

La primera etapa establece arquitectura, especificaciones, pruebas automatizadas y compilación continua. Las operaciones de escritura en dispositivos reales no se considerarán listas hasta superar pruebas con imágenes de prueba y unidades de laboratorio.

## Documentación

- [Arquitectura](docs/ARCHITECTURE.md)
- [Formatos y compatibilidad OPL](docs/FORMATS.md)
- [Análisis funcional de USBUtil 2.2](docs/USBUTIL-ANALYSIS.md)
- [Plan de desarrollo](docs/ROADMAP.md)
- [Contribuir](CONTRIBUTING.md)
- [Licencia MIT](LICENSE)

## Licencia

El código original de este repositorio se publica bajo MIT. Las especificaciones, marcas y componentes de terceros conservan sus propias licencias y atribuciones. No se incorporarán componentes GPL u otras dependencias incompatibles sin una decisión explícita y revisión de compatibilidad de licencias.
