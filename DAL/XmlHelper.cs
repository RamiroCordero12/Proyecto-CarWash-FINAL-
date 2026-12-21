using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace DAL
{
    /// <summary>Persistencia XML para cualquier tipo público serializable por XmlSerializer.</summary>
    public static class XmlHelper<T>
    {
        private static readonly object Sincronizacion = new object();

        public static void GrabarXML(string ruta, T datos)
        {
            lock (Sincronizacion) Guardar(ruta, datos);
        }

        public static T LeerXML(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) throw new ArgumentException("Debes indicar una ruta XML.", nameof(ruta));
            lock (Sincronizacion)
            {
                var ajustes = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                using (var lector = XmlReader.Create(ruta, ajustes))
                    return (T)new XmlSerializer(typeof(T)).Deserialize(lector);
            }
        }

        /// <summary>Reemplaza el contenido de un archivo existente por el nuevo objeto completo.</summary>
        public static void ModificarXML(string ruta, T datos)
        {
            lock (Sincronizacion)
            {
                if (string.IsNullOrWhiteSpace(ruta)) throw new ArgumentException("Debes indicar una ruta XML.", nameof(ruta));
                if (!File.Exists(ruta)) throw new FileNotFoundException("No existe el XML que deseas modificar.", ruta);
                Guardar(ruta, datos);
            }
        }

        private static void Guardar(string ruta, T datos)
        {
            if (string.IsNullOrWhiteSpace(ruta)) throw new ArgumentException("Debes indicar una ruta XML.", nameof(ruta));
            if (ReferenceEquals(datos, null)) throw new ArgumentNullException(nameof(datos));
            string destino = Path.GetFullPath(ruta);
            Directory.CreateDirectory(Path.GetDirectoryName(destino));
            string temporal = destino + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var ajustes = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true };
                using (var escritor = XmlWriter.Create(temporal, ajustes))
                    new XmlSerializer(typeof(T)).Serialize(escritor, datos);
                // Un fallo de serialización deja intacto el archivo anterior.
                if (File.Exists(destino)) File.Replace(temporal, destino, null);
                else File.Move(temporal, destino);
            }
            finally
            {
                if (File.Exists(temporal)) File.Delete(temporal);
            }
        }
    }
}
