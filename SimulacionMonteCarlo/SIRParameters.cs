namespace SimulacionMonteCarlo
{
    public class SIRParameters
    {
        public int FilasGrilla { get; set; } = 1000;
        public int ColumnasGrilla { get; set; } = 1000;
        public double ProbabilidadContagio { get; set; } = 0.05;
        public double ProbabilidadRecuperacion { get; set; } = 0.10;
        public double ProbabilidadMuerte { get; set; } = 0.01;
        public int InfectadosIniciales { get; set; } = 100;
        public int DiasDuracion { get; set; } = 365;
        public int Semilla { get; set; } = 42;
        public int RadioVecindad { get; set; } = 1;

        public double CalcularR0Teorico()
        {
            return ProbabilidadContagio / ProbabilidadRecuperacion;
        }

        public override string ToString()
        {
            return $"Grilla: {FilasGrilla}x{ColumnasGrilla}\n" +
                   $"P(Contagio): {ProbabilidadContagio:F4}\n" +
                   $"P(Recuperación): {ProbabilidadRecuperacion:F4}\n" +
                   $"P(Muerte): {ProbabilidadMuerte:F4}\n" +
                   $"R0 teórico: {CalcularR0Teorico():F2}\n" +
                   $"Días: {DiasDuracion}";
        }
    }
}
