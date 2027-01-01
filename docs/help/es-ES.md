# Guía de uso

Edita archivos binarios, examina bytes y compara archivos en hexadecimal.

Abre archivos con Ctrl+O o arrástralos al editor. Ctrl+N crea una pestaña. Arrastra una pestaña para moverla. Desplázate por la fila de pestañas con la rueda del ratón.

Un punto indica cambios sin guardar. Ctrl+S guarda el archivo. Ctrl+Shift+S permite cambiarle el nombre al guardar. Ctrl+Z deshace un cambio y Ctrl+Y lo rehace.

Escribe dos dígitos hexadecimales por byte. El primero modifica el byte de inmediato. Tab alterna entre hexadecimal y ASCII. Insert alterna entre insertar y sobrescribir. Usa Ctrl+E para seleccionar un bloque y Ctrl+Shift+F para ver cómo se repetirá un patrón antes de rellenar la selección.

Ctrl+F busca bytes o texto y distingue mayúsculas de minúsculas. En 49 44 ?? 00, ?? equivale a un byte cualquiera. Ctrl+H muestra las opciones de reemplazo. En modo hexadecimal, escribe los bytes de reemplazo sin comodines. Si dejas el campo vacío, al reemplazar se eliminarán los bytes coincidentes. Esc cancela la búsqueda.

Ctrl+G va a un desplazamiento. Cambiar el orden de los bytes en el inspector solo afecta a la interpretación de los valores. SHA-256 se calcula sobre la selección o el archivo completo, incluidos los cambios sin guardar. Ctrl+Shift+C compara archivos. Dos guiones (--) indican que falta un byte. F7 y Shift+F7 recorren las diferencias.

En el menú Ver, elige un idioma o usa el de Windows. Tras la primera importación, las ediciones portátil y de Microsoft Store guardan las preferencias por separado. Al borrar la lista de archivos recientes, se conservan los archivos en el disco.
