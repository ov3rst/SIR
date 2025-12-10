namespace SimulacionMonteCarlo
{
    public class Person
    {
        /// <summary>
        /// Estados posibles de una persona en el modelo SIR
        /// </summary>
        public enum Estado
        {
            Susceptible,  // Puede infectarse
            Infectado,    // Está infectado y puede contagiar
            Recuperado,   // Se recuperó y es inmune
            Muerto        // Falleció por la enfermedad
        }

        /// <summary>
        /// Representa una persona en la simulación epidemiológica
        /// </summary>
        public class Persona
        {
            public Estado EstadoActual { get; set; }
            public Estado EstadoSiguiente { get; set; }
            public int DiasInfectado { get; set; }

            public Persona(Estado estadoInicial = Estado.Susceptible)
            {
                EstadoActual = estadoInicial;
                EstadoSiguiente = estadoInicial;
                DiasInfectado = 0;
            }

            public void ActualizarEstado()
            {
                EstadoActual = EstadoSiguiente;
            }

            public void ResetearEstadoSiguiente()
            {
                EstadoSiguiente = EstadoActual;
            }
        }
    }
}
