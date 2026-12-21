using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using BLL.Bitacora;
using CarWash.BE;
using CarWash.BE.Bitacora;
using DAL;

namespace BLL
{
    /// <summary>
    /// Exportación e importación de clientes en formato XML.
    /// La importación valida el archivo contra un XSD (estructura + patrón del DNI)
    /// y luego aplica las mismas reglas regex que el alta manual (Validador).
    /// </summary>
    public class ClienteXmlBLL
    {
        public class ResultadoImportacion
        {
            public int Importados { get; set; }
            public int Omitidos { get; set; }
            public List<string> Errores { get; } = new List<string>();
        }

        private const string Xsd = @"<?xml version=""1.0"" encoding=""utf-8""?>
<xs:schema xmlns:xs=""http://www.w3.org/2001/XMLSchema"" elementFormDefault=""qualified"">
  <xs:element name=""Clientes"">
    <xs:complexType>
      <xs:sequence>
        <xs:element name=""Cliente"" minOccurs=""0"" maxOccurs=""unbounded"">
          <xs:complexType>
            <xs:sequence>
              <xs:element name=""Nombre"" type=""xs:string""/>
              <xs:element name=""Apellido"" type=""xs:string""/>
              <xs:element name=""Telefono"" type=""xs:string"" minOccurs=""0""/>
            </xs:sequence>
            <xs:attribute name=""dni"" use=""required"">
              <xs:simpleType>
                <xs:restriction base=""xs:string"">
                  <xs:pattern value=""[0-9]{7,8}""/>
                </xs:restriction>
              </xs:simpleType>
            </xs:attribute>
          </xs:complexType>
        </xs:element>
      </xs:sequence>
      <xs:attribute name=""fechaExportacion"" type=""xs:dateTime"" use=""optional""/>
      <xs:attribute name=""cantidad"" type=""xs:int"" use=""optional""/>
    </xs:complexType>
  </xs:element>
</xs:schema>";

        private ClienteDAL dal = new ClienteDAL();
        private RegistroBitacoraBLL bitacoraBLL = new RegistroBitacoraBLL();

        private int? UsuarioActualId()
        {
            return SesionActual.Instancia?.UsuarioLogueado?.IdUsuario;
        }

        /// <summary>Guarda todos los clientes en un archivo XML. Devuelve la cantidad exportada.</summary>
        public int Exportar(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta))
                throw new Exception("Debes indicar la ruta del archivo XML.");
            if (!ruta.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                ruta += ".xml";

            List<Cliente> clientes = dal.Listar();

            var archivo = new ClientesXml
            {
                FechaExportacion = DateTime.Now,
                Cantidad = clientes.Count,
                Clientes = clientes.Select(c => new ClienteXml
                {
                    DNI = c.DNI ?? "",
                    Nombre = c.Nombre ?? "",
                    Apellido = c.Apellido ?? "",
                    Telefono = c.Telefono ?? ""
                }).ToList()
            };
            if (File.Exists(ruta)) XmlHelper<ClientesXml>.ModificarXML(ruta, archivo);
            else XmlHelper<ClientesXml>.GrabarXML(ruta, archivo);

            bitacoraBLL.Registrar(UsuarioActualId(),
                $"Exportación de {clientes.Count} clientes a XML: {ruta}",
                "Clientes", Criticidad.Media);

            return clientes.Count;
        }

        /// <summary>
        /// Lee un XML de clientes, lo valida contra el XSD y da de alta los que no existen.
        /// Los clientes inválidos o repetidos no frenan la importación: se informan en el resultado.
        /// </summary>
        public ResultadoImportacion Importar(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta))
                throw new Exception("Debes seleccionar un archivo XML.");
            if (!File.Exists(ruta))
                throw new FileNotFoundException("El archivo seleccionado no existe: " + ruta);

            ClientesXml doc = CargarYValidar(ruta);
            ResultadoImportacion res = new ResultadoImportacion();

            foreach (ClienteXml el in doc.Clientes)
            {
                Cliente c = new Cliente
                {
                    DNI = (el.DNI ?? "").Trim(),
                    Nombre = (el.Nombre ?? "").Trim(),
                    Apellido = (el.Apellido ?? "").Trim(),
                    Telefono = (el.Telefono ?? "").Trim()
                };

                string error = Validador.ValidarCliente(c);
                if (error != null)
                {
                    res.Omitidos++;
                    res.Errores.Add($"DNI {c.DNI}: {error}");
                    continue;
                }

                if (dal.Existe(c.DNI))
                {
                    res.Omitidos++;
                    res.Errores.Add($"DNI {c.DNI}: ya existe un cliente con ese DNI.");
                    continue;
                }

                try
                {
                    dal.Agregar(c);
                    res.Importados++;
                }
                catch (Exception ex)
                {
                    res.Omitidos++;
                    res.Errores.Add($"DNI {c.DNI}: {ex.Message}");
                }
            }

            bitacoraBLL.Registrar(UsuarioActualId(),
                $"Importación de clientes desde XML ({res.Importados} importados, {res.Omitidos} omitidos): {ruta}",
                "Clientes", Criticidad.Media);

            return res;
        }

        private static ClientesXml CargarYValidar(string ruta)
        {
            XDocument doc;
            try
            {
                XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
                using (XmlReader reader = XmlReader.Create(ruta, settings))
                    doc = XDocument.Load(reader);
            }
            catch (XmlException ex)
            {
                throw new Exception("El archivo no es un XML bien formado: " + ex.Message);
            }

            XmlSchemaSet schemas = new XmlSchemaSet();
            using (StringReader sr = new StringReader(Xsd))
            using (XmlReader xr = XmlReader.Create(sr))
                schemas.Add("", xr);

            List<string> problemas = new List<string>();
            doc.Validate(schemas, (s, e) => problemas.Add(e.Message));
            if (problemas.Count > 0)
                throw new Exception("El XML no cumple el formato esperado: " + problemas[0]);

            return XmlHelper<ClientesXml>.LeerXML(ruta);
        }
    }
}
