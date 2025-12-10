using System.Diagnostics;
using static SimulacionMonteCarlo.Person;

namespace SimulacionMonteCarlo
{
    /// <summary>
    /// Simulador secuencial del modelo SIR en grilla 2D
    /// </summary>
    public class SimuladorSIRSecuencial
    {
        private readonly SIRParameters parametros;
        private Persona[,] grilla;
        private Random random;
        private List<EstadisticasDiarias> historialEstadisticas;
        private int infectadosAnteriores;

        public SimuladorSIRSecuencial(SIRParameters parametros)
        {
            this.parametros = parametros;
            this.random = new Random(parametros.Semilla);
            this.historialEstadisticas = new List<EstadisticasDiarias>();
            InicializarGrilla();
        }

        private void InicializarGrilla()
        {
            grilla = new Persona[parametros.FilasGrilla, parametros.ColumnasGrilla];

            for (int i = 0; i < parametros.FilasGrilla; i++)
            {
                for (int j = 0; j < parametros.ColumnasGrilla; j++)
                {
                    grilla[i, j] = new Persona(Estado.Susceptible);
                }
            }

            int infectados = 0;
            while (infectados < parametros.InfectadosIniciales)
            {
                int fila = random.Next(parametros.FilasGrilla);
                int col = random.Next(parametros.ColumnasGrilla);

                if (grilla[fila, col].EstadoActual == Estado.Susceptible)
                {
                    grilla[fila, col].EstadoActual = Estado.Infectado;
                    grilla[fila, col].EstadoSiguiente = Estado.Infectado;
                    infectados++;
                }
            }
        }

        public List<EstadisticasDiarias> Simular()
        {
            Stopwatch sw = Stopwatch.StartNew();

            for (int dia = 0; dia <= parametros.DiasDuracion; dia++)
            {
                var stats = CalcularEstadisticas(dia);
                historialEstadisticas.Add(stats);

                if (dia < parametros.DiasDuracion)
                {
                    ActualizarDia();
                }

                if (dia % 30 == 0)
                {
                    Console.WriteLine($"Día {dia}: I={stats.Infectados}, R0={stats.R0Estimado:F2}");
                }
            }

            sw.Stop();
            Console.WriteLine($"\nSimulación secuencial completada en {sw.Elapsed.TotalSeconds:F2}s");

            return historialEstadisticas;
        }

        private void ActualizarDia()
        {
            for (int i = 0; i < parametros.FilasGrilla; i++)
            {
                for (int j = 0; j < parametros.ColumnasGrilla; j++)
                {
                    grilla[i, j].ResetearEstadoSiguiente();
                }
            }

            for (int i = 0; i < parametros.FilasGrilla; i++)
            {
                for (int j = 0; j < parametros.ColumnasGrilla; j++)
                {
                    ActualizarPersona(i, j);
                }
            }

            for (int i = 0; i < parametros.FilasGrilla; i++)
            {
                for (int j = 0; j < parametros.ColumnasGrilla; j++)
                {
                    grilla[i, j].ActualizarEstado();
                }
            }
        }

        private void ActualizarPersona(int fila, int col)
        {
            var persona = grilla[fila, col];

            switch (persona.EstadoActual)
            {
                case Estado.Susceptible:
                    if (TieneVecinosInfectados(fila, col))
                    {
                        if (random.NextDouble() < parametros.ProbabilidadContagio)
                        {
                            persona.EstadoSiguiente = Estado.Infectado;
                            persona.DiasInfectado = 0;
                        }
                    }
                    break;

                case Estado.Infectado:
                    persona.DiasInfectado++;

                    if (random.NextDouble() < parametros.ProbabilidadMuerte)
                    {
                        persona.EstadoSiguiente = Estado.Muerto;
                    }
                    else if (random.NextDouble() < parametros.ProbabilidadRecuperacion)
                    {
                        persona.EstadoSiguiente = Estado.Recuperado;
                    }
                    break;

                case Estado.Recuperado:
                case Estado.Muerto:
                    break;
            }
        }

        private bool TieneVecinosInfectados(int fila, int col)
        {
            int radio = parametros.RadioVecindad;

            for (int di = -radio; di <= radio; di++)
            {
                for (int dj = -radio; dj <= radio; dj++)
                {
                    if (di == 0 && dj == 0) continue;

                    int ni = fila + di;
                    int nj = col + dj;

                    if (ni < 0) ni += parametros.FilasGrilla;
                    if (ni >= parametros.FilasGrilla) ni -= parametros.FilasGrilla;
                    if (nj < 0) nj += parametros.ColumnasGrilla;
                    if (nj >= parametros.ColumnasGrilla) nj -= parametros.ColumnasGrilla;

                    if (grilla[ni, nj].EstadoActual == Estado.Infectado)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private EstadisticasDiarias CalcularEstadisticas(int dia)
        {
            var stats = new EstadisticasDiarias { Dia = dia };

            for (int i = 0; i < parametros.FilasGrilla; i++)
            {
                for (int j = 0; j < parametros.ColumnasGrilla; j++)
                {
                    switch (grilla[i, j].EstadoActual)
                    {
                        case Estado.Susceptible: stats.Susceptibles++; break;
                        case Estado.Infectado: stats.Infectados++; break;
                        case Estado.Recuperado: stats.Recuperados++; break;
                        case Estado.Muerto: stats.Muertos++; break;
                    }
                }
            }

            stats.NuevosInfectados = stats.Infectados - infectadosAnteriores;

            if (infectadosAnteriores > 0 && stats.NuevosInfectados > 0)
            {
                stats.R0Estimado = (double)stats.NuevosInfectados / infectadosAnteriores;
            }

            infectadosAnteriores = stats.Infectados;

            return stats;
        }

        public Persona[,] ObtenerGrilla() => grilla;
    }
}
