"use strict";

document.addEventListener("DOMContentLoaded", () => {
    const contenedor = document.getElementById("estadisticas");
    if (!contenedor) return;

    const api = contenedor.dataset.api;
    const comboProvincia = document.getElementById("provincia");
    const comboParqueo = document.getElementById("parqueo");
    const campoFecha = document.getElementById("fecha");
    const boton = document.getElementById("btnConsultar");
    const mensaje = document.getElementById("mensajeConsulta");

    const parqueos = Array.from(comboParqueo.querySelectorAll("option[value]"))
        .filter(x => x.value !== "");

    const horas = Array.from({ length: 24 },
        (_, hora) => String(hora).padStart(2, "0"));

    const graficos = {
        total: crearGrafico("graficoTotal", "Total", "#17324d"),
        sedan: crearGrafico("graficoSedan", "Sedan", "#0d6efd"),
        cuatroPorCuatro: crearGrafico(
            "graficoCuatroPorCuatro", "4x4", "#198754"),
        otros: crearGrafico("graficoOtros", "Otros", "#fd7e14")
    };

    let consultaActual = null;

    function crearGrafico(id, etiqueta, color) {
        return new Chart(document.getElementById(id), {
            type: "bar",
            data: {
                labels: horas,
                datasets: [{
                    label: etiqueta,
                    data: Array(24).fill(0),
                    backgroundColor: color
                }]
            },
            options: {
                scales: {
                    x: {
                        title: { display: true, text: "Hora" },
                        ticks: { autoSkip: false }
                    },
                    y: { beginAtZero: true, ticks: { precision: 0 } }
                }
            }
        });
    }

    function mensajeEstado(texto, tipo = "info") {
        mensaje.className = `alert alert-${tipo}`;
        mensaje.textContent = texto;
    }

    function fechaHoy() {
        const hoy = new Date();
        const mes = String(hoy.getMonth() + 1).padStart(2, "0");
        const dia = String(hoy.getDate()).padStart(2, "0");
        return `${hoy.getFullYear()}-${mes}-${dia}`;
    }

    function filtrarParqueos() {
        const provincia = comboProvincia.value;

        comboParqueo.replaceChildren(new Option("Seleccione un parqueo", ""));

        parqueos
            .filter(x => provincia !== "" &&
                x.dataset.provincia === provincia)
            .forEach(x => comboParqueo.appendChild(x));
    }

    function actualizarGraficos(datos) {
        for (const [campo, grafico] of Object.entries(graficos)) {
            grafico.data.datasets[0].data = datos.map(x => x[campo]);
            grafico.update();
        }
    }

    async function cargarEstadisticas() {
        const consulta = consultaActual;

        const parametros = new URLSearchParams({
            idParqueo: consulta.idParqueo,
            fecha: consulta.fecha,
            entradas: consulta.entradas
        });

        const respuesta = await fetch(`${api}?${parametros}`, {
            headers: { Accept: "application/json" }
        });

        if (!respuesta.ok) {
            throw new Error(`Error HTTP ${respuesta.status}`);
        }

        const datos = await respuesta.json();

        if (consulta !== consultaActual) return;

        actualizarGraficos(datos);

        const total = datos.reduce((suma, x) => suma + x.total, 0);
        const movimiento = consulta.entradas === "true"
            ? "entradas" : "salidas";
        const enVivo = consulta.fecha === fechaHoy()
            ? " Actualización automática activa." : "";

        mensajeEstado(total === 0
            ? `No hay ${movimiento} registradas para la fecha seleccionada.${enVivo}`
            : `Total de ${movimiento}: ${total}.${enVivo}`,
            total === 0 ? "warning" : "success");
    }

    async function consultar() {
        if (!comboParqueo.value || !campoFecha.value) {
            mensajeEstado(
                "Seleccione provincia, parqueo y fecha.", "warning");
            return;
        }

        consultaActual = {
            idParqueo: comboParqueo.value,
            fecha: campoFecha.value,
            entradas: document.querySelector(
                "input[name='movimiento']:checked").value
        };

        try {
            await cargarEstadisticas();
        } catch {
            mensajeEstado("No se pudieron cargar las estadísticas.", "danger");
        }
    }

    const conexion = new signalR.HubConnectionBuilder()
        .withUrl(contenedor.dataset.hub)
        .withAutomaticReconnect()
        .build();

    conexion.on("EstadisticasActualizadas", async idParqueo => {
        if (!consultaActual ||
            String(idParqueo) !== consultaActual.idParqueo ||
            consultaActual.fecha !== fechaHoy()) return;

        try {
            await cargarEstadisticas();
        } catch {
            mensajeEstado("No se pudieron actualizar las estadísticas.", "danger");
        }
    });

    conexion.start().catch(() =>
        mensajeEstado("No se pudo conectar con SignalR.", "danger"));

    comboProvincia.addEventListener("change", filtrarParqueos);
    boton.addEventListener("click", consultar);

    filtrarParqueos();
});
