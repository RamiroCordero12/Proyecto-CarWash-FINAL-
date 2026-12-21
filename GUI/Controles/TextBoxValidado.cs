using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using BLL;

namespace GUI.Controles
{
    public enum TipoValidacion { Texto, Dni, Nombre, Telefono, Email, Patente, Cuit }

    public class TextBoxValidado : TextBox
    {
        [DefaultValue(TipoValidacion.Texto)]
        public TipoValidacion Tipo { get; set; }
        [DefaultValue(true)]
        public bool Requerido { get; set; } = true;
        [Browsable(false)]
        public bool TieneError { get; private set; }

        private Color colorNormal = SystemColors.Window;
        private bool pintando;

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (!pintando) colorNormal = BackColor;
        }

        public bool ValidarEntrada()
        {
            string valor = Text.Trim();
            bool valido = !Requerido && valor.Length == 0;
            if (valor.Length > 0)
            {
                switch (Tipo)
                {
                    case TipoValidacion.Dni: valido = Validador.EsDni(valor); break;
                    case TipoValidacion.Nombre: valido = Validador.EsNombre(valor); break;
                    case TipoValidacion.Telefono: valido = Validador.EsTelefono(valor); break;
                    case TipoValidacion.Email: valido = Validador.EsEmail(valor); break;
                    case TipoValidacion.Patente: valido = Validador.EsPatente(valor); break;
                    case TipoValidacion.Cuit: valido = Validador.EsCuit(valor); break;
                    default: valido = true; break;
                }
            }
            Pintar(!valido);
            return valido;
        }

        public void ReiniciarValidacion() { Pintar(false); }

        private void Pintar(bool error)
        {
            TieneError = error;
            pintando = true;
            try { BackColor = error ? Color.LightPink : colorNormal; }
            finally { pintando = false; }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            // Limpiar el formulario devuelve el estado inicial; al guardar se revisan los vacíos.
            if (Text.Length == 0) ReiniciarValidacion();
            else ValidarEntrada();
        }

        protected override void OnValidating(CancelEventArgs e)
        {
            ValidarEntrada();
            base.OnValidating(e);
        }
    }
}
