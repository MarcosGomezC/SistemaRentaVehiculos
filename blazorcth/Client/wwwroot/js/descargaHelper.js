//   función para convertir la URL de una imagen a Base64
window.urlADataUrl = (url) => {
    return new Promise((resolve, reject) => {
        const img = new Image();
        img.crossOrigin = 'Anonymous'; // Importante para CORS si la imagen es externa
        img.onload = function () {
            const canvas = document.createElement('canvas');
            const ctx = canvas.getContext('2d');
            canvas.width = this.naturalWidth;
            canvas.height = this.naturalHeight;
            ctx.drawImage(this, 0, 0);

            // Obtener la URL Base64
            const dataURL = canvas.toDataURL('image/jpeg', 1.0); // Usar 'image/jpeg' o 'image/png'
            resolve(dataURL);
        };
        img.onerror = function (err) {
            console.error('Error al cargar la imagen para Base64:', url, err);
            reject(new Error('No se pudo cargar la imagen.'));
        };
        img.src = url;
    });
};


window.descargarPDF = (elementoId, nombreArchivo) => {
    const element = document.getElementById(elementoId);
    if (!element) {
        console.error('Elemento con ID ' + elementoId + ' no encontrado.');
        return;
    }
    
    var opt = {
        margin: 10,
        filename: nombreArchivo + '.pdf',
        image: { type: 'jpeg', quality: 0.98 },
        html2canvas: { scale: 2 },
        jsPDF: { unit: 'mm', format: 'a4', orientation: 'portrait' }
    };
    html2pdf().set(opt).from(element).save();
};

window.BlazorDownloadFile = function (filename, contentType, data) {
    // Crear un blob desde los bytes
    const blob = new Blob([new Uint8Array(data)], { type: contentType });

    // Crear un enlace temporal
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;

    // Simular clic en el enlace
    document.body.appendChild(link);
    link.click();

    // Limpiar
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
};