using System;
using System.Drawing;
using System.Windows.Forms;

namespace GUI.Controles
{
    /// <summary>Al entrar crece 100 px de ancho y alto y pasa de verde a rojo.</summary>
    public class BotonAnimado : Button
    {
        private readonly Timer animacion;
        private Rectangle reposo;
        private int avance;
        private bool resaltado;

        public BotonAnimado()
        {
            BackColor = Color.Green;
            ForeColor = Color.White;
            UseVisualStyleBackColor = false;
            animacion = new Timer { Interval = 15 };
            animacion.Tick += Animar;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            if (!DesignMode && Enabled)
            {
                if (avance == 0) reposo = Bounds;
                resaltado = true;
                animacion.Start();
            }
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            resaltado = false;
            animacion.Start();
            base.OnMouseLeave(e);
        }

        private void Animar(object sender, EventArgs e)
        {
            avance = Math.Max(0, Math.Min(100, avance + (resaltado ? 10 : -10)));
            Bounds = new Rectangle(reposo.X - avance / 2, reposo.Y - avance / 2,
                reposo.Width + avance, reposo.Height + avance);
            BackColor = Color.FromArgb(255 * avance / 100, 128 * (100 - avance) / 100, 0);
            if (avance == 0 || avance == 100) animacion.Stop();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled && avance > 0)
            {
                animacion.Stop();
                Bounds = reposo;
                avance = 0;
                resaltado = false;
                BackColor = Color.Green;
            }
            base.OnEnabledChanged(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animacion != null) animacion.Dispose();
            base.Dispose(disposing);
        }
    }
}
