using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace CarWash.BE
{
    // Contrato compatible con los archivos Clientes/Cliente y el XSD existentes.
    [XmlRoot("Clientes")]
    public class ClientesXml
    {
        [XmlAttribute("fechaExportacion")]
        public DateTime FechaExportacion { get; set; }
        [XmlAttribute("cantidad")]
        public int Cantidad { get; set; }
        [XmlElement("Cliente")]
        public List<ClienteXml> Clientes { get; set; } = new List<ClienteXml>();
    }

    public class ClienteXml
    {
        [XmlAttribute("dni")]
        public string DNI { get; set; }
        [XmlElement(Order = 0)]
        public string Nombre { get; set; }
        [XmlElement(Order = 1)]
        public string Apellido { get; set; }
        [XmlElement(Order = 2)]
        public string Telefono { get; set; }
    }
}
