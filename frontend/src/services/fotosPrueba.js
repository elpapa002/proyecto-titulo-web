// fotos de los productos de ejemplo (las mismas que carga backend/database/03_fotos.sql)
import fotoPoleronBordadoOsorno from "../assets/productos/01-poleron-bordado-osorno.jpg";
import fotoGorroLanaChilota from "../assets/productos/02-gorro-lana-chilota.jpg";
import fotoBufandaLanaMerino from "../assets/productos/03-bufanda-lana-merino.jpg";
import fotoPoleronInfantilBordado from "../assets/productos/04-poleron-infantil-bordado.jpg";
import fotoTallerBordado from "../assets/productos/05-taller-bordado.jpg";
import fotoPoleronLisoAlgodon from "../assets/productos/06-poleron-liso-algodon.jpg";
import fotoTablaRauli from "../assets/productos/07-tabla-rauli.jpg";
import fotoReparacionMuebles from "../assets/productos/08-reparacion-muebles.jpg";
import fotoMielUlmo from "../assets/productos/09-miel-ulmo.jpg";
import fotoMermeladaMurta from "../assets/productos/10-mermelada-murta.jpg";
import fotoPackMielMermeladas from "../assets/productos/11-pack-miel-mermeladas.jpg";
import fotoClaseCerveza from "../assets/productos/12-clase-cerveza.jpg";
import fotoPackCervezas from "../assets/productos/13-pack-cervezas.jpg";
import fotoTazaGreda from "../assets/productos/14-taza-greda.jpg";
import fotoPlatosGreda from "../assets/productos/15-platos-greda.jpg";

export const fotosPrueba = [
  { id: 1, productoId: 1, url: fotoPoleronBordadoOsorno },
  { id: 2, productoId: 2, url: fotoGorroLanaChilota },
  { id: 3, productoId: 3, url: fotoBufandaLanaMerino },
  { id: 4, productoId: 4, url: fotoPoleronInfantilBordado },
  { id: 5, productoId: 5, url: fotoTallerBordado },
  { id: 6, productoId: 6, url: fotoPoleronLisoAlgodon },
  { id: 7, productoId: 7, url: fotoTablaRauli },
  { id: 8, productoId: 8, url: fotoReparacionMuebles },
  { id: 9, productoId: 9, url: fotoMielUlmo },
  { id: 10, productoId: 10, url: fotoMermeladaMurta },
  { id: 11, productoId: 11, url: fotoPackMielMermeladas },
  { id: 12, productoId: 12, url: fotoClaseCerveza },
  { id: 13, productoId: 13, url: fotoPackCervezas },
  { id: 14, productoId: 14, url: fotoTazaGreda },
  { id: 15, productoId: 15, url: fotoPlatosGreda },
];

// texto alternativo de la foto principal de cada producto
export const textosFoto = {
  1: "Polerón azul marino con dos volcanes bordados en hilo blanco en el pecho",
  2: "Gorro tejido de lana natural en tonos crudo y gris",
  3: "Bufanda azul marino de lana merino doblada, con flecos",
  4: "Polerón rojo de niño con un copihue bordado en el pecho",
  5: "Bastidor de bordado con flores a medio bordar, hilos de colores y tijeras",
  6: "Polerón blanco liso de algodón",
  7: "Tabla de raulí con queso, aceitunas y pan en una esquina",
  8: "Silla de madera nativa restaurada y barnizada en un taller",
  9: "Frasco de miel de ulmo con flores de ulmo y un cucharón de madera",
  10: "Frasco de mermelada de murta con murtas frescas y una cuchara",
  11: "Caja de regalo con un frasco de miel y dos de mermelada",
  12: "Olla cervecera, malta, lúpulo y tres vasos de cerveza",
  13: "Pack de seis cervezas y tres vasos: rubia, roja y negra",
  14: "Taza de greda negra con flores blancas grabadas",
  15: "Cuatro platos de greda negra con un borde blanco",
};
