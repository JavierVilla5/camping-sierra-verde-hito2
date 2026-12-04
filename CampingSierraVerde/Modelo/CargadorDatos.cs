using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Xml;

namespace CampingSierraVerde.Modelo
{
    /// <summary>
    /// Carga los datos de prueba desde los XML incluidos como recurso del proyecto (técnica de la
    /// sesión 5). No hay persistencia: los datos viven solo en memoria. Si un XML está mal formado o
    /// una referencia no existe se lanza InvalidDataException con un mensaje que dice dónde está el fallo.
    /// </summary>
    public static class CargadorDatos
    {
        private const string FormatoFecha = "dd/MM/yyyy HH:mm";

        // ===== Utilidades de lectura =====

        /// <summary>
        /// Convierte una ruta del XML («Imagenes/avatar1.png») en la dirección absoluta del recurso
        /// dentro del ejecutable. Una ruta relativa se resolvería contra el directorio de trabajo
        /// del proceso (no contra el proyecto) y la imagen no se encontraría al lanzar la
        /// aplicación desde Visual Studio o con doble clic en el .exe.
        /// </summary>
        public static Uri RutaRecurso(string rutaRelativa)
        {
            return new Uri("pack://application:,,,/" + rutaRelativa.TrimStart('/'), UriKind.Absolute);
        }

        private static List<XmlElement> Elementos(string fichero)
        {
            var doc = new XmlDocument();
            var recurso = Application.GetResourceStream(new Uri("Datos/" + fichero, UriKind.Relative));
            doc.Load(recurso.Stream);
            // Se saltan los comentarios
            return doc.DocumentElement.ChildNodes.OfType<XmlElement>().ToList();
        }

        private static Exception Error(string fichero, XmlElement elemento, string mensaje)
        {
            return new InvalidDataException("Datos/" + fichero + ", <" + elemento.Name + ">: " + mensaje);
        }

        private static string Texto(XmlElement e, string atributo)
        {
            return e.GetAttribute(atributo);
        }

        private static int Entero(XmlElement e, string atributo)
        {
            string valor = e.GetAttribute(atributo);
            return valor.Length == 0 ? 0 : int.Parse(valor, CultureInfo.InvariantCulture);
        }

        private static decimal Decimal(XmlElement e, string atributo)
        {
            string valor = e.GetAttribute(atributo);
            return valor.Length == 0 ? 0m : decimal.Parse(valor, CultureInfo.InvariantCulture);
        }

        private static bool Booleano(XmlElement e, string atributo)
        {
            return e.GetAttribute(atributo).Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Lista separada por punto y coma, sin elementos vacíos.</summary>
        private static List<string> Lista(XmlElement e, string atributo)
        {
            return e.GetAttribute(atributo)
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToList();
        }

        private static T Enumeracion<T>(string fichero, XmlElement e, string atributo) where T : struct
        {
            T valor;
            if (!Enum.TryParse(e.GetAttribute(atributo), out valor))
                throw Error(fichero, e, "el valor «" + e.GetAttribute(atributo) + "» de " + atributo + " no es válido");
            return valor;
        }

        // ===== Carga de cada archivo =====

        public static List<Usuario> CargarUsuarios()
        {
            var listado = new List<Usuario>();
            foreach (XmlElement e in Elementos("usuarios.xml"))
            {
                var usuario = new Usuario();
                usuario.Login = Texto(e, "Login");
                usuario.Contrasena = Texto(e, "Contrasena");
                usuario.Nombre = Texto(e, "Nombre");
                usuario.Apellidos = Texto(e, "Apellidos");
                usuario.Foto = RutaRecurso(Texto(e, "Foto"));
                usuario.UltimoAcceso = DateTime.ParseExact(Texto(e, "UltimoAcceso"),
                    FormatoFecha, CultureInfo.InvariantCulture);
                listado.Add(usuario);
            }
            return listado;
        }

        private static List<Alojamiento> CargarAlojamientos()
        {
            const string fichero = "alojamientos.xml";
            var listado = new List<Alojamiento>();
            foreach (XmlElement e in Elementos(fichero))
            {
                Alojamiento alojamiento;
                if (e.Name == "Parcela")
                {
                    alojamiento = new Parcela
                    {
                        Agua = Booleano(e, "Agua"),
                        Luz = Booleano(e, "Luz"),
                        Desague = Booleano(e, "Desague"),
                        Setos = Booleano(e, "Setos"),
                        Sombra = Booleano(e, "Sombra")
                    };
                }
                else if (e.Name == "Bungalow")
                {
                    alojamiento = new Bungalow
                    {
                        Equipamiento = Lista(e, "Equipamiento"),
                        Descripcion = Texto(e, "Descripcion"),
                        Fotos = Lista(e, "Fotos").Select(RutaRecurso).ToList()
                    };
                }
                else
                {
                    throw Error(fichero, e, "solo se admiten Parcela y Bungalow");
                }

                alojamiento.Codigo = Texto(e, "Codigo");
                alojamiento.Categoria = Texto(e, "Categoria");
                alojamiento.Estado = Enumeracion<EstadoAlojamiento>(fichero, e, "Estado");
                alojamiento.Tamanio = Entero(e, "Tamanio");
                alojamiento.Ubicacion = Texto(e, "Ubicacion");
                alojamiento.CapacidadMaxima = Entero(e, "CapacidadMaxima");
                alojamiento.EstanciaMinima = Entero(e, "EstanciaMinima");
                alojamiento.Observaciones = Texto(e, "Observaciones");
                listado.Add(alojamiento);
            }
            return listado;
        }

        private static List<Tarifa> CargarTarifas()
        {
            const string fichero = "tarifas.xml";
            var listado = new List<Tarifa>();
            foreach (XmlElement e in Elementos(fichero))
            {
                listado.Add(new Tarifa
                {
                    Categoria = Texto(e, "Categoria"),
                    Temporada = Enumeracion<Temporada>(fichero, e, "Temporada"),
                    PrecioNoche = Decimal(e, "PrecioNoche")
                });
            }
            return listado;
        }

        private static List<Monitor> CargarMonitores()
        {
            var listado = new List<Monitor>();
            foreach (XmlElement e in Elementos("monitores.xml"))
            {
                listado.Add(new Monitor
                {
                    Codigo = Texto(e, "Codigo"),
                    Nombre = Texto(e, "Nombre"),
                    Apellidos = Texto(e, "Apellidos"),
                    Foto = RutaRecurso(Texto(e, "Foto")),
                    Telefonos = Lista(e, "Telefonos"),
                    Correos = Lista(e, "Correos"),
                    Idiomas = Lista(e, "Idiomas"),
                    Formacion = Texto(e, "Formacion"),
                    DiasDisponibles = Lista(e, "DiasDisponibles")
                });
            }
            return listado;
        }

        /// <summary>Las fechas del XML son relativas a «hoy»: DesdeHoy días hasta la entrada y Noches de estancia.</summary>
        private static List<Reserva> CargarReservas(DatosCamping datos)
        {
            const string fichero = "reservas.xml";
            var listado = new List<Reserva>();
            foreach (XmlElement e in Elementos(fichero))
            {
                string codigoAlojamiento = Texto(e, "Alojamiento");
                Alojamiento alojamiento = datos.BuscarAlojamiento(codigoAlojamiento);
                if (alojamiento == null)
                    throw Error(fichero, e, "la reserva " + Texto(e, "Codigo") + " usa el alojamiento «" +
                        codigoAlojamiento + "», que no existe");

                DateTime entrada = datos.Hoy.Date.AddDays(Entero(e, "DesdeHoy"));
                listado.Add(new Reserva
                {
                    Codigo = Texto(e, "Codigo"),
                    Alojamiento = alojamiento,
                    FechaEntrada = entrada,
                    FechaSalida = entrada.AddDays(Entero(e, "Noches")),
                    Titular = Texto(e, "Titular"),
                    Telefonos = Texto(e, "Telefonos"),
                    Email = Texto(e, "Email"),
                    Ocupantes = Entero(e, "Ocupantes"),
                    Solicitudes = Texto(e, "Solicitudes"),
                    HoraLlegada = Texto(e, "HoraLlegada"),
                    HoraSalida = Texto(e, "HoraSalida"),
                    Estado = Enumeracion<EstadoReserva>(fichero, e, "Estado")
                });
            }
            return listado;
        }

        private static List<Actividad> CargarActividades(DatosCamping datos)
        {
            const string fichero = "actividades.xml";
            var listado = new List<Actividad>();
            foreach (XmlElement e in Elementos(fichero))
            {
                var monitores = new List<Monitor>();
                foreach (string codigo in Lista(e, "Monitores"))
                {
                    Monitor monitor = datos.BuscarMonitor(codigo);
                    if (monitor == null)
                        throw Error(fichero, e, "la actividad «" + Texto(e, "Nombre") + "» usa el monitor «" +
                            codigo + "», que no existe");
                    monitores.Add(monitor);
                }

                listado.Add(new Actividad
                {
                    Nombre = Texto(e, "Nombre"),
                    Monitores = monitores,
                    Dias = Lista(e, "Dias"),
                    HoraInicio = Texto(e, "HoraInicio"),
                    HoraFin = Texto(e, "HoraFin"),
                    CupoMinimo = Entero(e, "CupoMinimo"),
                    CupoMaximo = Entero(e, "CupoMaximo"),
                    Inscritos = Entero(e, "Inscritos"),
                    Destinatarios = Enumeracion<Destinatarios>(fichero, e, "Destinatarios"),
                    PrecioHora = Decimal(e, "PrecioHora"),
                    PrecioMes = Decimal(e, "PrecioMes"),
                    Zona = Texto(e, "Zona"),
                    Descripcion = Texto(e, "Descripcion"),
                    Material = Texto(e, "Material")
                });
            }
            return listado;
        }

        /// <summary>Carga todos los archivos y resuelve las relaciones entre ellos.</summary>
        public static DatosCamping CargarTodo()
        {
            var datos = new DatosCamping();
            datos.Usuarios.AddRange(CargarUsuarios());
            datos.Alojamientos.AddRange(CargarAlojamientos());
            datos.Tarifas.AddRange(CargarTarifas());
            datos.Monitores.AddRange(CargarMonitores());
            datos.Reservas.AddRange(CargarReservas(datos));      // necesita los alojamientos
            datos.Actividades.AddRange(CargarActividades(datos)); // necesita los monitores
            return datos;
        }
    }
}
