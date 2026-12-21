using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CarWash.BE
{
    public class ServiIndividual : IComponenteServicio
    {
        public int IdServicio { get; set; }
        public string Nombre { get; set; }
        public string Descripcion   { get; set; }
        public decimal Precio { get; set; }

        public decimal ObtenerPrecio()
        {
            return Precio;
        }
        public string ObtenerDescripcion()
        {
            // Descripcion no se guarda en la base: si está vacía se usa el nombre,
            // así PaqueteServicio.ObtenerDescripcion() no devuelve ", , ,".
            return string.IsNullOrWhiteSpace(Descripcion) ? Nombre : Descripcion;
        }
        public override string ToString() =>
            string.IsNullOrWhiteSpace(Descripcion)
                ? $"{IdServicio} - {Nombre} - {Precio}"
                : $"{IdServicio} - {Nombre} - {Descripcion} - {Precio}";
        
    }
}
