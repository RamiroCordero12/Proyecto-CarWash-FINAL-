using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;
using BLL;
using CarWash.BE;
using DAL;
using GUI;
using GUI.Controles;

public class BotonPrueba : BotonAnimado
{
    public void Entrar() { OnMouseEnter(EventArgs.Empty); }
    public void Salir() { OnMouseLeave(EventArgs.Empty); }
}

public class Pruebas
{
    static int cantidad;
    static string carpeta;
    static void Verificar(bool condicion, string mensaje)
    {
        if (!condicion) throw new Exception("FALLO: " + mensaje);
        cantidad++;
        Console.WriteLine("OK " + mensaje);
    }
    static void Rechaza(Action accion, string mensaje)
    {
        bool fallo = false;
        try { accion(); } catch { fallo = true; }
        Verificar(fallo, mensaje);
    }
    static void EsperarAnimacion()
    {
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        while (reloj.ElapsedMilliseconds < 450)
        {
            Application.DoEvents();
            Thread.Sleep(5);
        }
    }
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            carpeta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "evidencia");
            Directory.CreateDirectory(carpeta);
            if (args.Contains("--sin-config"))
            {
                try { var s = new ConexionBD().CadenaConexion; }
                catch (ConfigurationErrorsException) { Console.WriteLine("OK error claro ante configuración faltante"); return 0; }
                throw new Exception("No rechazó la configuración faltante");
            }
            if (args.Contains("--config-alternativa"))
            {
                using (var prueba = new ConexionBD().ValidarConexion())
                    Verificar(prueba.DataSource == "servidor-prueba" && prueba.Database == "BasePrueba", "cambiar configuración cambia servidor sin recompilar");
                return 0;
            }
            var conexion = new ConexionBD();
            using (var normal = conexion.ValidarConexion())
            using (var master = conexion.ValidarConexionMaster())
            {
                Verificar(normal.ConnectionString == conexion.CadenaConexion, "conexión leída desde App.config");
                var a = new SqlConnectionStringBuilder(normal.ConnectionString);
                var b = new SqlConnectionStringBuilder(master.ConnectionString);
                Verificar(b.InitialCatalog == "master" && b.DataSource == a.DataSource && b.IntegratedSecurity == a.IntegratedSecurity,
                    "conexión master conserva servidor y autenticación");
                if (args.Contains("--database"))
                {
                    normal.Open();
                    using (var cmd = normal.CreateCommand())
                    {
                        cmd.CommandText = "SELECT DB_NAME()";
                        Verificar((string)cmd.ExecuteScalar() == "CarWashDB", "conexión real con CarWashDB sin modificar datos");
                    }
                }
            }

            Verificar(Validador.EsCuit("20-12345678-6") && Validador.EsCuit("20123456786"), "CUIT con y sin guiones");
            foreach (var s in new[] { null, "", "20-12345678-7", "20-123456786", "2012345678-6", "00000000000", "20-12345678-X", "２０１２３４５６７８６", "20123456786\nX" })
                Verificar(!Validador.EsCuit(s), "CUIT inválido rechazado: " + (s ?? "null"));

            string ruta = Path.Combine(carpeta, "clientes.xml");
            var archivo = new ClientesXml
            {
                FechaExportacion = DateTime.Now, Cantidad = 1,
                Clientes = new List<ClienteXml> { new ClienteXml { DNI = "30111222", Nombre = "José", Apellido = "D'Ángelo & Hijos", Telefono = "" } }
            };
            XmlHelper<ClientesXml>.GrabarXML(ruta, archivo);
            var leido = XmlHelper<ClientesXml>.LeerXML(ruta);
            Verificar(leido.Clientes[0].Apellido == archivo.Clientes[0].Apellido && leido.Cantidad == 1, "XML conserva acentos y caracteres escapados");
            var validar = typeof(ClienteXmlBLL).GetMethod("CargarYValidar", BindingFlags.NonPublic | BindingFlags.Static);
            var validado = (ClientesXml)validar.Invoke(null, new object[] { ruta });
            Verificar(validado.Clientes.Count == 1, "XML exportado cumple el XSD de clientes");
            leido.Clientes[0].Nombre = "María";
            XmlHelper<ClientesXml>.ModificarXML(ruta, leido);
            Verificar(XmlHelper<ClientesXml>.LeerXML(ruta).Clientes[0].Nombre == "María", "ModificarXML reemplaza los datos correctamente");
            string antiguo = Path.Combine(carpeta, "clientes-formato-anterior.xml");
            File.WriteAllText(antiguo, "<Clientes><Cliente dni=\"30111222\"><Nombre>Juan</Nombre><Apellido>Pérez</Apellido></Cliente></Clientes>");
            var previo = (ClientesXml)validar.Invoke(null, new object[] { antiguo });
            Verificar(previo.Clientes[0].DNI == "30111222" && previo.Clientes[0].Telefono == null, "importación compatible con XML previo y teléfono omitido");
            File.WriteAllText(antiguo, "<Clientes><Cliente dni=\"abc\"><Nombre>Juan</Nombre><Apellido>Pérez</Apellido></Cliente></Clientes>");
            Rechaza(() => validar.Invoke(null, new object[] { antiguo }), "XSD rechaza DNI inválido antes de importar");
            var lista = new List<string> { "uno", "dos" };
            string generico = Path.Combine(carpeta, "generico.xml");
            XmlHelper<List<string>>.GrabarXML(generico, lista);
            Verificar(XmlHelper<List<string>>.LeerXML(generico).SequenceEqual(lista), "XML genérico funciona con otro tipo");
            Rechaza(() => XmlHelper<ClientesXml>.ModificarXML(Path.Combine(carpeta, "inexistente.xml"), archivo), "ModificarXML exige archivo existente");
            Rechaza(() => XmlHelper<ClientesXml>.GrabarXML(ruta, null), "XML rechaza objeto nulo");
            Verificar(XmlHelper<ClientesXml>.LeerXML(ruta).Clientes[0].Nombre == "María", "error de escritura conserva archivo anterior");
            Rechaza(() => XmlHelper<object>.GrabarXML(ruta, new Cliente()), "tipo no serializable se rechaza sin reemplazar el destino");
            Verificar(XmlHelper<ClientesXml>.LeerXML(ruta).Clientes[0].Nombre == "María", "fallo de serialización conserva el XML anterior");
            Verificar(Directory.GetFiles(carpeta, "*.tmp").Length == 0, "fallo de serialización no deja temporales");
            string peligroso = Path.Combine(carpeta, "dtd.xml");
            File.WriteAllText(peligroso, "<!DOCTYPE Clientes [<!ENTITY dato SYSTEM 'file:///C:/inexistente'>]><Clientes>&dato;</Clientes>");
            Rechaza(() => XmlHelper<ClientesXml>.LeerXML(peligroso), "XML bloquea DTD y entidades externas");
            File.WriteAllText(peligroso, "<Clientes>");
            Rechaza(() => XmlHelper<ClientesXml>.LeerXML(peligroso), "XML mal formado informa error");

            using (var texto = new TextBoxValidado { Tipo = TipoValidacion.Email, Requerido = false, BackColor = Color.Ivory })
            {
                Verificar(texto.ValidarEntrada(), "email opcional vacío válido");
                texto.Text = "correo-invalido";
                Verificar(texto.TieneError && texto.BackColor == Color.LightPink, "entrada inválida se marca rosada");
                texto.Text = "alumno@ejemplo.com";
                Verificar(texto.ValidarEntrada() && texto.BackColor == Color.Ivory, "entrada corregida recupera color original");
                texto.Tipo = TipoValidacion.Cuit;
                texto.Text = "20-12345678-6";
                Verificar(texto.ValidarEntrada(), "control de texto admite la regla CUIT");
                texto.Requerido = true;
                texto.Clear();
                Verificar(!texto.ValidarEntrada() && texto.BackColor == Color.LightPink, "campo obligatorio vacío se marca al validar");
                texto.ReiniciarValidacion();
                Verificar(!texto.TieneError && texto.BackColor == Color.Ivory, "limpiar restaura el estado inicial");
            }
            foreach (var caso in new[] {
                new { Tipo = TipoValidacion.Dni, Bien = "30111222", Mal = "abc" },
                new { Tipo = TipoValidacion.Nombre, Bien = "María", Mal = "123" },
                new { Tipo = TipoValidacion.Patente, Bien = "AB123CD", Mal = "AB1" },
                new { Tipo = TipoValidacion.Telefono, Bien = "+54 11 1234 5678", Mal = "casa" }
            })
            using (var texto = new TextBoxValidado { Tipo = caso.Tipo })
            {
                texto.Text = caso.Mal; Verificar(!texto.ValidarEntrada(), caso.Tipo + " inválido");
                texto.Text = caso.Bien; Verificar(texto.ValidarEntrada(), caso.Tipo + " válido");
            }

            using (var contenedor = new Form())
            using (var boton = new BotonPrueba { Bounds = new Rectangle(70, 70, 160, 35) })
            {
                contenedor.Controls.Add(boton);
                Rectangle original = boton.Bounds;
                for (int i = 0; i < 3; i++)
                {
                    boton.Entrar(); EsperarAnimacion();
                    Verificar(boton.Width == original.Width + 100 && boton.Height == original.Height + 100 && boton.BackColor == Color.FromArgb(255,0,0), "hover crece exactamente 100 px en ambos ejes y pasa a rojo");
                    boton.Salir(); EsperarAnimacion();
                    Verificar(boton.Bounds == original && boton.BackColor.ToArgb() == Color.Green.ToArgb(), "salir restaura tamaño posición y verde sin crecimiento acumulado");
                }
                boton.Entrar(); EsperarAnimacion(); boton.Enabled = false;
                Verificar(boton.Bounds == original, "deshabilitar detiene y restablece animación");
            }

            if (args.Contains("--database"))
            {
                using (var form = new FormClientes())
                {
                    form.ShowInTaskbar = false;
                    form.Opacity = 0;
                    form.Show();
                    Application.DoEvents();
                    var dni = (TextBoxValidado)form.Controls.Find("txtDni", true)[0];
                    dni.Text = "incorrecto";
                    foreach (string nombre in new[] { "btnExportarXml", "btnImportarXml" })
                    {
                        var b = (BotonAnimado)form.Controls.Find(nombre, true)[0];
                        Rectangle ampliado = new Rectangle(b.Left - 50, b.Top - 50, b.Width + 100, b.Height + 100);
                        Verificar(form.ClientRectangle.Contains(ampliado), nombre + " expandido cabe dentro del formulario");
                        Verificar(!ampliado.IntersectsWith(form.Controls.Find("dgvClientes", true)[0].Bounds) &&
                            !ampliado.IntersectsWith(form.Controls.Find("panelFormulario", true)[0].Bounds), nombre + " no tapa grilla ni formulario");
                    }
                    using (var captura = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(captura, new Rectangle(Point.Empty, form.Size));
                        captura.Save(Path.Combine(carpeta, "clientes-validacion.png"));
                    }
                    var exportar = (BotonAnimado)form.Controls.Find("btnExportarXml", true)[0];
                    typeof(BotonAnimado).GetMethod("OnMouseEnter", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(exportar, new object[] { EventArgs.Empty });
                    EsperarAnimacion();
                    using (var captura = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(captura, new Rectangle(Point.Empty, form.Size));
                        captura.Save(Path.Combine(carpeta, "clientes-hover.png"));
                    }
                }
            }
            Console.WriteLine("TOTAL: " + cantidad + " comprobaciones correctas");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
