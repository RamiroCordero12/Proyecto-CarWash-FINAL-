using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CarWash.BE.Bitacora;
using DAL;
using DAL.Bitacora;

namespace BLL.Bitacora
{
    public class RegistroBitacoraBLL
    {

        private RegistroBitacoraDAL dal = new RegistroBitacoraDAL();
        public void Registrar(int? idUsuario, string accion, string modulo, Criticidad criticidad)
        {
            dal.Registrar(idUsuario, accion, modulo, criticidad);
        }

        public List<RegistroBitacoraBE> Listar()
        {
            return dal.Listar();
        }

        // Filtro combinado — LINQ/Lambda tal como pide RFC-03.
        // Todos los parámetros son opcionales (null = no filtrar por ese campo).
        public List<RegistroBitacoraBE> Filtrar(
            string nombreUsuario = null,
            DateTime? desde = null,
            DateTime? hasta = null,
            Criticidad? criticidad = null,
            string modulo = null)
        {
            var todos = dal.Listar();

            var query = todos.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(nombreUsuario))
            query = query.Where(r => r.NombreUsuario
                .IndexOf(nombreUsuario, StringComparison.OrdinalIgnoreCase) >= 0);

            if (desde.HasValue)
            query = query.Where(r => r.FechaHora.Date >= desde.Value.Date);

            if (hasta.HasValue)
            query = query.Where(r => r.FechaHora.Date <= hasta.Value.Date);

            if (criticidad.HasValue)
            query = query.Where(r => r.Criticidad == criticidad.Value);

            if (!string.IsNullOrWhiteSpace(modulo))
            query = query.Where(r => r.Modulo
                .IndexOf(modulo, StringComparison.OrdinalIgnoreCase) >= 0);

            return query.OrderByDescending(r => r.FechaHora).ToList();
        }

        /// <summary>
        /// Exporta a XML los registros de bitácora recibidos (normalmente los que muestra la grilla filtrada).
        /// Devuelve la cantidad exportada.
        /// </summary>
        public int ExportarXml(List<RegistroBitacoraBE> registros, string ruta)
        {
            if (registros == null) throw new Exception("No hay registros para exportar.");
            if (string.IsNullOrWhiteSpace(ruta)) throw new Exception("Debes indicar la ruta del archivo XML.");
            if (!ruta.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) ruta += ".xml";

            XDocument doc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("Bitacora",
                    new XAttribute("fechaExportacion", XmlConvert.ToString(DateTime.Now, XmlDateTimeSerializationMode.Unspecified)),
                    new XAttribute("cantidad", registros.Count),
                    registros.Select(r => new XElement("Registro",
                        new XAttribute("id", r.IdBitacora),
                        new XElement("FechaHora", XmlConvert.ToString(r.FechaHora, XmlDateTimeSerializationMode.Unspecified)),
                        new XElement("Usuario", r.NombreUsuario ?? ""),
                        new XElement("Modulo", r.Modulo ?? ""),
                        new XElement("Criticidad", r.Criticidad.ToString()),
                        new XElement("Accion", r.Accion ?? "")))));

            string dir = Path.GetDirectoryName(ruta);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            doc.Save(ruta);

            int? idUsuario = SesionActual.Instancia?.UsuarioLogueado?.IdUsuario;
            Registrar(idUsuario, $"Exportación de {registros.Count} registros de bitácora a XML: {ruta}",
                "Bitacora", Criticidad.Media);
            return registros.Count;
        }
    }
}
