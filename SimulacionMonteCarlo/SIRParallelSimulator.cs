using System.Diagnostics;
using static SimulacionMonteCarlo.Person;

namespace SimulacionMonteCarlo
{
    // <summary>
    /// Simulador paralelo del modelo SIR usando descomposición de dominio
    /// </summary>
    public class SimuladorSIRParalelo
    {
        private readonly SIRParameters parametros;
        private Persona[,] grilla;
        private Random random;
        private List<EstadisticasDiarias> historialEstadisticas;
        private int infectadosAnteriores;
        private int numCores;

        public SimuladorSIRParalelo(SIRParameters parametros, int numCores = -1)
        {
            this.parametros = parametros;
            this.random = new Random(parametros.Semilla);
            this.historialEstadisticas = new List<EstadisticasDiarias>();
            this.numCores = numCores > 0 ? numCores : Environment.ProcessorCount;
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
                var stats = CalcularEstadisticasParalelo(dia);
                historialEstadisticas.Add(stats);

                if (dia < parametros.DiasDuracion)
                {
                    ActualizarDiaParalelo();
                }

                if (dia % 30 == 0)
                {
                    Console.WriteLine($"Día {dia}: I={stats.Infectados}, R0={stats.R0Estimado:F2}");
                }
            }

            sw.Stop();
            Console.WriteLine($"\nSimulación paralela ({numCores} cores) completada en {sw.Elapsed.TotalSeconds:F2}s");

            return historialEstadisticas;
        }

        private void ActualizarDiaParalelo()
        {
            int filasTotal = parametros.FilasGrilla;
            int filasPorBloque = (int)Math.Ceiling((double)filasTotal / numCores);

            // Fase 1: Resetear estados siguientes
            Parallel.For(0, numCores, new ParallelOptions { MaxDegreeOfParallelism = numCores }, bloque =>
            {
                int filaInicio = bloque * filasPorBloque;
                int filaFin = Math.Min(filaInicio + filasPorBloque, filasTotal);

                for (int i = filaInicio; i < filaFin; i++)
                {
                    for (int j = 0; j < parametros.ColumnasGrilla; j++)
                    {
                        grilla[i, j].ResetearEstadoSiguiente();
                    }
                }
            });

            // Fase 2: Calcular nuevos estados (con RNG local por thread)
            Parallel.For(0, numCores, new ParallelOptions { MaxDegreeOfParallelism = numCores }, bloque =>
            {
                int filaInicio = bloque * filasPorBloque;
                int filaFin = Math.Min(filaInicio + filasPorBloque, filasTotal);

                // RNG local para thread-safety
                Random localRandom = new Random(parametros.Semilla + bloque);

                for (int i = filaInicio; i < filaFin; i++)
                {
                    for (int j = 0; j < parametros.ColumnasGrilla; j++)
                    {
                        ActualizarPersona(i, j, localRandom);
                    }
                }
            });

            // Fase 3: Aplicar cambios
            Parallel.For(0, numCores, new ParallelOptions { MaxDegreeOfParallelism = numCores }, bloque =>
            {
                int filaInicio = bloque * filasPorBloque;
                int filaFin = Math.Min(filaInicio + filasPorBloque, filasTotal);

                for (int i = filaInicio; i < filaFin; i++)
                {
                    for (int j = 0; j < parametros.ColumnasGrilla; j++)
                    {
                        grilla[i, j].ActualizarEstado();
                    }
                }
            });
        }

        private void ActualizarPersona(int fila, int col, Random localRandom)
        {
            var persona = grilla[fila, col];

            switch (persona.EstadoActual)
            {
                case Estado.Susceptible:
                    if (TieneVecinosInfectados(fila, col))
                    {
                        if (localRandom.NextDouble() < parametros.ProbabilidadContagio)
                        {
                            persona.EstadoSiguiente = Estado.Infectado;
                            persona.DiasInfectado = 0;
                        }
                    }
                    break;

                case Estado.Infectado:
                    persona.DiasInfectado++;

                    if (localRandom.NextDouble() < parametros.ProbabilidadMuerte)
                    {
                        persona.EstadoSiguiente = Estado.Muerto;
                    }
                    else if (localRandom.NextDouble() < parametros.ProbabilidadRecuperacion)
                    {
                        persona.EstadoSiguiente = Estado.Recuperado;
                    }
                    break;

                case Estado.Recuperado:
                case Estado.Muerto:
                    // Estados finales, no cambian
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

                    // Condiciones periódicas de frontera (toroidal) - Ghost cells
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

        private EstadisticasDiarias CalcularEstadisticasParalelo(int dia)
        {
            int filasTotal = parametros.FilasGrilla;
            int filasPorBloque = (int)Math.Ceiling((double)filasTotal / numCores);

            // Reducción paralela de contadores
            var resultadosParciales = new int[numCores, 4]; // S, I, R, M

            Parallel.For(0, numCores, new ParallelOptions { MaxDegreeOfParallelism = numCores }, bloque =>
            {
                int filaInicio = bloque * filasPorBloque;
                int filaFin = Math.Min(filaInicio + filasPorBloque, filasTotal);

                int localS = 0, localI = 0, localR = 0, localM = 0;

                for (int i = filaInicio; i < filaFin; i++)
                {
                    for (int j = 0; j < parametros.ColumnasGrilla; j++)
                    {
                        switch (grilla[i, j].EstadoActual)
                        {
                            case Estado.Susceptible: localS++; break;
                            case Estado.Infectado: localI++; break;
                            case Estado.Recuperado: localR++; break;
                            case Estado.Muerto: localM++; break;
                        }
                    }
                }

                resultadosParciales[bloque, 0] = localS;
                resultadosParciales[bloque, 1] = localI;
                resultadosParciales[bloque, 2] = localR;
                resultadosParciales[bloque, 3] = localM;
            });

            // Reducción final
            var stats = new EstadisticasDiarias { Dia = dia };
            for (int i = 0; i < numCores; i++)
            {
                stats.Susceptibles += resultadosParciales[i, 0];
                stats.Infectados += resultadosParciales[i, 1];
                stats.Recuperados += resultadosParciales[i, 2];
                stats.Muertos += resultadosParciales[i, 3];
            }

            stats.NuevosInfectados = stats.Infectados - infectadosAnteriores;

            // Estimar R0: nuevos casos / casos existentes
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
