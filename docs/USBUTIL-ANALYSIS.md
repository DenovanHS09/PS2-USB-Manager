# Análisis funcional de USBUtil 2.2

## Alcance del análisis

Se realizó un inventario del archivo ZIP aportado por el usuario y un análisis estático básico del ejecutable. No se ejecutó el programa, no se realizó ingeniería inversa exhaustiva y no se verificó el comportamiento real de cada opción.

El ejecutable identificado era PE32 para Windows x86 y contenía cadenas compatibles con una aplicación Delphi. Se observaron referencias a ISO9660, CD/DVD, sectores y errores de imagen ISO.

## Funciones identificadas por nombres internos

- ConvertirISOajuego
- Recuperarjuegos
- ListadeJuegosCompatibles
- CrearjuegodesdeDCDVD
- Parchearjuego
- ChequearISOJUEGO
- Extraer
- OpcionesdeJUEGOS
- RipearJUEGO
- AbrirISOExplorarModificar
- IncluirPS2Loader
- InyectarPS2Load
- Eventos de conexión y desconexión USB

Estos nombres son indicios de funciones presentes, no una garantía de que funcionen como su nombre sugiere ni una especificación completa.

## Archivos observados en el paquete

El ZIP incluía el ejecutable USBUtil v2.2 rev1.0, PS2LOAD.ELF, imágenes IOPRP, archivos de datos auxiliares y una lista de títulos/anotaciones de compatibilidad. También incluía un índice de paquetes que menciona módulos IRX como DEV9 y CDVDSTM.

## Uso permitido de estos hallazgos

El proyecto implementará comportamientos equivalentes mediante código propio y especificaciones públicas. No se copiará el ejecutable, código, recursos, módulos ELF/IRX ni bases de datos propietarias. Las anotaciones de compatibilidad no se redistribuirán sin aclarar primero su licencia y procedencia.

## Funciones que se evaluarán

1. Importar ISO y crear juegos desde medios ópticos.
2. Explorar ISO9660 y extraer archivos.
3. Validar y recuperar bibliotecas OPL/USBExtreme.
4. Verificar integridad de imágenes y partes.
5. Gestionar opciones de compatibilidad con datos documentados.
6. Gestionar módulos externos aportados por el usuario, sin incluirlos en el instalador.
7. Detectar unidades extraíbles y diagnosticar problemas.

La prioridad inicial será la biblioteca OPL por USB: es el núcleo más verificable y permite construir pruebas reproducibles antes de abordar funciones avanzadas.
