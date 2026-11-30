import { useState } from "react";
import { Box, Dialog, DialogActions, DialogContent, Divider, IconButton, Typography } from "@mui/material";
import CloseIcon from "@mui/icons-material/Close";
import SendOutlinedIcon from "@mui/icons-material/SendOutlined";
import CustomButton from "../../atoms/Button/CustomButton";
import FormField from "../../molecules/FormField/FormField";
import useUser from "../../../contexts/UserContext/useUser";
import { DIAS_VIGENCIA } from "../../../services/cotizacionService";
import { formatearPrecio, hoyIso } from "../../../utils/formato";

const MENSAJE_BASE = "Hola, me gustaría saber el precio de estos productos para la cantidad indicada.";

// items: [{ productoId, varianteId, nombre, variante, tipo, precio, cantidad }]
// sirve para un producto (desde su ficha) o para todo el carro
const QuoteRequestDialog = ({ tienda, vendedorId, items, onCerrar, onEnviar }) => {
  const { usuario } = useUser();
  const [cantidades, setCantidades] = useState(items.map((item) => String(item.cantidad || 1)));
  const [datos, setDatos] = useState({ fechaRequerida: "", mensaje: "" });
  const [errores, setErrores] = useState({});
  const [enviando, setEnviando] = useState(false);

  const cambiarCantidad = (i, valor) => {
    setCantidades(cantidades.map((c, j) => (j === i ? valor.replace(/\D/g, "") : c)));
    setErrores({ ...errores, [`cantidad${i}`]: undefined });
  };

  const cambiar = (e) => {
    const { name, value } = e.target;
    setDatos({ ...datos, [name]: value });
    setErrores({ ...errores, [name]: undefined });
  };

  const validar = () => {
    const e = {};
    cantidades.forEach((c, i) => {
      const numero = Number(c);
      if (!/^\d+$/.test(c) || numero < 1 || numero > 9999) e[`cantidad${i}`] = "Entre 1 y 9999.";
    });
    if (datos.fechaRequerida && datos.fechaRequerida < hoyIso()) e.fechaRequerida = "La fecha no puede ser pasada.";
    const largo = datos.mensaje.trim().length;
    // el mensaje es opcional; si lo escribe tiene que explicar algo
    if (largo > 0 && largo < 10) e.mensaje = "Escribe al menos 10 caracteres o déjalo vacío.";
    else if (largo > 500) e.mensaje = "El mensaje puede tener como máximo 500 caracteres.";
    return e;
  };

  const enviar = async (evento) => {
    evento.preventDefault();
    const nuevosErrores = validar();
    setErrores(nuevosErrores);
    if (Object.keys(nuevosErrores).length > 0) return;

    const datosCotizacion = {
      clienteId: usuario.id,
      vendedorId,
      items: items.map((item, i) => ({
        productoId: item.productoId,
        varianteId: item.varianteId ?? null,
        nombre: item.variante ? `${item.nombre} (${item.variante})` : item.nombre,
        cantidad: Number(cantidades[i]),
      })),
      mensaje: datos.mensaje.trim() || MENSAJE_BASE,
      fechaRequerida: datos.fechaRequerida || null,
    };
    console.log("Datos para solicitar cotización:", datosCotizacion);

    setEnviando(true);
    await onEnviar(datosCotizacion);
    setEnviando(false);
  };

  const uno = items.length === 1;

  return (
    <Dialog
      open
      onClose={onCerrar}
      maxWidth="sm"
      fullWidth
      slotProps={{ paper: { component: "form", onSubmit: enviar, noValidate: true } }}
    >
      <Box sx={{ px: 3, pt: 3, pr: 7, position: "relative" }}>
        <Typography variant="h2">Solicitar cotización</Typography>
        <Typography sx={{ mt: 0.5 }}>
          A {tienda}. Revisa {uno ? "la cantidad" : "las cantidades"} y envía; lo demás es opcional.
        </Typography>
        <IconButton onClick={onCerrar} aria-label="Cerrar" sx={{ position: "absolute", top: 20, right: 16 }}>
          <CloseIcon />
        </IconButton>
      </Box>

      <DialogContent sx={{ pt: "20px !important" }}>
        <Box sx={{ border: "1px solid", borderColor: "text.primary", borderRadius: 1, px: 1.5 }}>
          {items.map((item, i) => (
            <Box key={`${item.productoId}-${item.varianteId ?? ""}`}>
              {i > 0 && <Divider />}
              <Box sx={{ display: "flex", alignItems: "center", gap: 2, py: 1.5, flexWrap: "wrap" }}>
                <Box sx={{ flex: 1, minWidth: 180 }}>
                  <Typography sx={{ fontWeight: 600 }}>{item.nombre}</Typography>
                  {item.variante && <Typography variant="body2">{item.variante}</Typography>}
                  <Typography variant="body2">Precio de referencia {formatearPrecio(item.precio)}</Typography>
                </Box>
                <FormField
                  label={item.tipo === "Servicio" ? "Cupos" : "Cantidad"}
                  required
                  value={cantidades[i]}
                  onChange={(e) => cambiarCantidad(i, e.target.value)}
                  error={Boolean(errores[`cantidad${i}`])}
                  helperText={errores[`cantidad${i}`]}
                  slotProps={{ htmlInput: { inputMode: "numeric", maxLength: 4, "aria-label": `Cantidad de ${item.nombre}` } }}
                  sx={{ width: 120 }}
                />
              </Box>
            </Box>
          ))}
        </Box>

        <FormField
          label="¿Para cuándo lo necesitas? (opcional)"
          name="fechaRequerida"
          type="date"
          value={datos.fechaRequerida}
          onChange={cambiar}
          error={Boolean(errores.fechaRequerida)}
          helperText={errores.fechaRequerida ?? "Desde hoy en adelante"}
          slotProps={{ htmlInput: { min: hoyIso() } }}
          sx={{ mt: 2 }}
        />
        <FormField
          label="Mensaje para el emprendedor (opcional)"
          name="mensaje"
          multiline
          minRows={3}
          placeholder={MENSAJE_BASE}
          value={datos.mensaje}
          onChange={cambiar}
          error={Boolean(errores.mensaje)}
          helperText={errores.mensaje ?? `Si lo dejas vacío se envía el texto de ejemplo (${datos.mensaje.trim().length}/500)`}
          slotProps={{ htmlInput: { maxLength: 500 } }}
          sx={{ mt: 2 }}
        />
        <Typography variant="body2" sx={{ mt: 2 }}>
          El emprendedor responde con sus valores, que se mantienen por {DIAS_VIGENCIA} días. La respuesta te llega como
          aviso y la ves en Mis cotizaciones.
        </Typography>
      </DialogContent>

      <DialogActions sx={{ px: 3, pb: 3, gap: 1 }}>
        <CustomButton tono="contorno" onClick={onCerrar}>
          Cancelar
        </CustomButton>
        <CustomButton type="submit" startIcon={<SendOutlinedIcon />} disabled={enviando}>
          {enviando ? "Enviando..." : "Enviar solicitud"}
        </CustomButton>
      </DialogActions>
    </Dialog>
  );
};

export default QuoteRequestDialog;
