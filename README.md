# Compra y Venta

Grupo 2 - Tecnologías Web y Móviles, Sección 1

## Integrantes

1. Rodolfo Bernier
2. José Cáceres
3. Joaquín Coronado
4. Nicolás Donoso
5. Carlos Fernández
6. Matías Guzmán
7. Sebastián Hernández
8. Belén Lobo

## Estructura del repositorio

```
/
├── backend/     API REST en ASP.NET Core (.NET 8) y la base de datos
│   ├── CompraVenta.Api/   Controllers, Models, DTOs, Data, Migrations, Utilidades
│   └── database/          scripts de PostgreSQL (tablas y datos de ejemplo)
├── frontend/    página en React + Material UI con Atomic Design
├── postman/     colección de Postman con todos los endpoints
├── Minutas/     minutas semanales de las reuniones del grupo
├── raspberry/   instalador y pasos para dejar todo en la Raspberry
└── README.md
```

1. `backend/`: ver `backend/README.md` y `backend/database/README.md`.
2. `frontend/`: el código está en `frontend/src/` (atoms, molecules, organisms, templates y pages).
3. `postman/`: `CompraVenta.postman_collection.json`.
4. `Minutas/`: una minuta por reunión, en PDF.
5. `raspberry/`: `instalar.sh` deja todo funcionando con un solo comando; los pasos están en `raspberry/README.md`.

## Cómo ejecutarlo

Hay tres formas, según lo que se quiera probar.

1. Solo el frontend, con datos de prueba: `cd frontend`, `npm install`, `npm run dev` y abrir http://localhost:5173. Sin archivo `.env` se usan los datos de `frontend/src/services/datosPrueba.js` y se entra con cualquier clave.
2. Frontend y backend en el mismo computador: levantar el backend como dice `backend/README.md`, copiar `frontend/.env.example` como `frontend/.env`, dejar `VITE_USAR_BACKEND=true` y correr `npm run dev` dentro de `frontend/`.
3. Todo en la Raspberry: clonar el repositorio en la Raspberry y ejecutar `bash raspberry/instalar.sh`. La página y la API quedan en `http://IP_RASPBERRY:5000`. Ver `raspberry/README.md`.

## Usuarios de ejemplo

En el login están los botones "Recorrer el prototipo como". Con el backend la clave de todos es `Clave2026`.

1. Cliente: Camila Rojas, RUN 20.456.789-1
2. Emprendedor: Diego Fuentes (Darnell Bros), RUN 16.903.557-1
3. Administrador: Carlos Run, RUN 11.111.111-1

## Qué incluye

1. Cliente: inicio con ofertas y categorías, búsqueda, ficha de producto y de servicio con fotos y elección de talla y color, lista de deseos y carro (se guardan al recargar), despacho o retiro en el local, pago y boleta (se puede descargar en PDF), mis compras con seguimiento, calificar, devoluciones, cotizaciones desde la ficha del producto o desde el carro (con reajuste semanal cuando expiran y descarga en PDF), mensajes, avisos y mi perfil con direcciones, teléfonos y varios correos.
2. Emprendedor: resumen, publicaciones con fotos, variantes (talla, color, SKU, stock y precio) y productos relacionados, ofertas, categorías, ventas y pedidos con despacho, cotizaciones (con descarga en PDF), preguntas, devoluciones, costos de envío por comuna, región o peso y retiro en el local, reportes de ventas con descarga en PDF, mensajes y avisos.
3. Administrador: resumen de la plataforma con datos reales y descarga en PDF, catálogo, usuarios (con restablecer clave), compañías y categorías.
4. Formularios con campos obligatorios marcados con *, validación de formatos y fechas (no se aceptan fechas pasadas donde no corresponde) y `console.log` de cada envío sin mostrar contraseñas.
5. Cada producto de ejemplo trae su foto (`backend/database/03_fotos.sql` y `frontend/src/assets/productos`).
6. Backend con 84 endpoints, validaciones, respuestas `{ success, message, data, errors }`, contraseñas con bcrypt y sesión con token.

## Contraseñas y sesión

1. La clave sale del navegador ya cifrada con bcrypt (`frontend/src/utils/clave.js`), nunca en texto plano.
2. El backend solo acepta claves cifradas y las vuelve a cifrar con bcrypt antes de guardarlas.
3. Al iniciar sesión el backend entrega un token firmado. Sin token las rutas responden 401, y cada persona solo puede ver o cambiar lo suyo (403 si intenta otra cosa). Las tareas de administración son solo del administrador.
4. La conexión a la base (con su clave) va en un archivo `.env` que no se sube a GitHub.

## Pruebas

1. Postman: `postman/CompraVenta.postman_collection.json`, con la secuencia de demostración, casos de éxito y de error para cada grupo de endpoints, y casos de seguridad (269 peticiones, 572 pruebas). Ver `backend/README.md`.
2. Para dejar la base como al principio se vuelven a ejecutar los scripts de `backend/database/`.

## Commits

Trabajamos todos en la rama main. Antes de empezar se hace git pull, y cada commit lleva un mensaje corto con lo que se hizo, por ejemplo "Pantalla de login".
