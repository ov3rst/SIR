using System.Drawing;
using System.Drawing.Imaging;
using static SimulacionMonteCarlo.Person;
using Font = System.Drawing.Font;

namespace SimulacionMonteCarlo
{
    /// <summary>
    /// Genera visualizaciones de la simulación epidemiológica
    /// </summary>
    public class VisualizadorSIR
    {
        private readonly SIRParameters parametros;
        private readonly Color colorSusceptible = Color.FromArgb(100, 200, 255); // Azul claro
        private readonly Color colorInfectado = Color.FromArgb(255, 50, 50);     // Rojo
        private readonly Color colorRecuperado = Color.FromArgb(100, 255, 100);  // Verde
        private readonly Color colorMuerto = Color.FromArgb(50, 50, 50);         // Gris oscuro

        public VisualizadorSIR(SIRParameters parametros)
        {
            this.parametros = parametros;
        }

        /// <summary>
        /// Genera una imagen de la grilla
        /// </summary>
        public Bitmap GenerarImagenGrilla(Persona[,] grilla, int escala = 1)
        {
            int ancho = parametros.ColumnasGrilla * escala;
            int alto = parametros.FilasGrilla * escala;

            Bitmap bmp = new Bitmap(ancho, alto);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                for (int i = 0; i < parametros.FilasGrilla; i++)
                {
                    for (int j = 0; j < parametros.ColumnasGrilla; j++)
                    {
                        Color color = ObtenerColor(grilla[i, j].EstadoActual);

                        using (SolidBrush brush = new SolidBrush(color))
                        {
                            g.FillRectangle(brush, j * escala, i * escala, escala, escala);
                        }
                    }
                }
            }

            return bmp;
        }

        /// <summary>
        /// Genera imagen comparativa lado a lado
        /// </summary>
        public Bitmap GenerarComparacion(Persona[,] grillaSeq, Persona[,] grillaPar, int dia, int escala = 1)
        {
            int anchoGrilla = parametros.ColumnasGrilla * escala;
            int altoGrilla = parametros.FilasGrilla * escala;
            int margen = 20;
            int espacioTexto = 40;

            Bitmap bmp = new Bitmap(anchoGrilla * 2 + margen * 3, altoGrilla + espacioTexto + margen * 2);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);

                // Dibujar grilla secuencial
                var imgSeq = GenerarImagenGrilla(grillaSeq, escala);
                g.DrawImage(imgSeq, margen, espacioTexto + margen);
                imgSeq.Dispose();

                // Dibujar grilla paralela
                var imgPar = GenerarImagenGrilla(grillaPar, escala);
                g.DrawImage(imgPar, anchoGrilla + margen * 2, espacioTexto + margen);
                imgPar.Dispose();

                // Títulos
                using (System.Drawing.Font font = new("Arial", 12, FontStyle.Bold))
                using (Brush brush = new SolidBrush(Color.Black))
                {
                    g.DrawString($"Secuencial - Día {dia}", font, brush, margen, margen);
                    g.DrawString($"Paralelo - Día {dia}", font, brush, anchoGrilla + margen * 2, margen);
                }

                // Leyenda
                DibujarLeyenda(g, margen, altoGrilla + espacioTexto + margen + 5);
            }

            return bmp;
        }

        private void DibujarLeyenda(Graphics g, int x, int y)
        {
            int tamañoCuadro = 15;
            int espaciado = 80;

            using (System.Drawing.Font font = new Font("Arial", 9))
            using (Brush textBrush = new SolidBrush(Color.Black))
            {
                // Susceptible
                using (Brush brush = new SolidBrush(colorSusceptible))
                {
                    g.FillRectangle(brush, x, y, tamañoCuadro, tamañoCuadro);
                    g.DrawString("Susceptible", font, textBrush, x + tamañoCuadro + 5, y);
                }

                // Infectado
                using (Brush brush = new SolidBrush(colorInfectado))
                {
                    g.FillRectangle(brush, x + espaciado, y, tamañoCuadro, tamañoCuadro);
                    g.DrawString("Infectado", font, textBrush, x + espaciado + tamañoCuadro + 5, y);
                }

                // Recuperado
                using (Brush brush = new SolidBrush(colorRecuperado))
                {
                    g.FillRectangle(brush, x + espaciado * 2, y, tamañoCuadro, tamañoCuadro);
                    g.DrawString("Recuperado", font, textBrush, x + espaciado * 2 + tamañoCuadro + 5, y);
                }

                // Muerto
                using (Brush brush = new SolidBrush(colorMuerto))
                {
                    g.FillRectangle(brush, x + espaciado * 3, y, tamañoCuadro, tamañoCuadro);
                    g.DrawString("Muerto", font, textBrush, x + espaciado * 3 + tamañoCuadro + 5, y);
                }
            }
        }

        private Color ObtenerColor(Estado estado)
        {
            return estado switch
            {
                Estado.Susceptible => colorSusceptible,
                Estado.Infectado => colorInfectado,
                Estado.Recuperado => colorRecuperado,
                Estado.Muerto => colorMuerto,
                _ => Color.Black
            };
        }

        /// <summary>
        /// Guarda una serie de imágenes para crear una animación
        /// </summary>
        public void GuardarFrame(string directorio, Persona[,] grilla, int dia, string prefijo = "frame")
        {
            Directory.CreateDirectory(directorio);

            var imagen = GenerarImagenGrilla(grilla, 1);
            string archivo = Path.Combine(directorio, $"{prefijo}_{dia:D4}.png");
            imagen.Save(archivo, ImageFormat.Png);
            imagen.Dispose();
        }

        /// <summary>
        /// Guarda frame comparativo
        /// </summary>
        public void GuardarFrameComparacion(string directorio, Persona[,] grillaSeq, Persona[,] grillaPar, int dia)
        {
            Directory.CreateDirectory(directorio);

            var imagen = GenerarComparacion(grillaSeq, grillaPar, dia, 1);
            string archivo = Path.Combine(directorio, $"comparacion_{dia:D4}.png");
            imagen.Save(archivo, ImageFormat.Png);
            imagen.Dispose();
        }
    }
}
