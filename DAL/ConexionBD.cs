using System.Configuration;
using System.Data.SqlClient;

namespace DAL
{
    public class ConexionBD
    {
        public string CadenaConexion
        {
            get
            {
                var configuracion = ConfigurationManager.ConnectionStrings["CarWashDB"];
                if (configuracion == null || string.IsNullOrWhiteSpace(configuracion.ConnectionString))
                    throw new ConfigurationErrorsException(
                        "Falta la cadena de conexión CarWashDB en el archivo de configuración de la aplicación.");
                return configuracion.ConnectionString;
            }
        }

        // El llamador es responsable de abrir y liberar la conexión con using.
        public SqlConnection ValidarConexion()
        {
            return new SqlConnection(CadenaConexion);
        }

        public SqlConnection ValidarConexionMaster()
        {
            var builder = new SqlConnectionStringBuilder(CadenaConexion)
            {
                InitialCatalog = "master"
            };
            return new SqlConnection(builder.ConnectionString);
        }
    }
}
