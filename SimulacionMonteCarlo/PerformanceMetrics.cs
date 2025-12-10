namespace SimulacionMonteCarlo
{
    public class MetricasRendimiento
    {
        public string Modo { get; set; }
        public int NumCores { get; set; }
        public double TiempoTotal { get; set; }
        public double TiempoPromedioPorDia { get; set; }
        public double SpeedUp { get; set; }
        public double Eficiencia { get; set; }

        public string ToCSV()
        {
            return $"{Modo},{NumCores},{TiempoTotal:F4},{TiempoPromedioPorDia:F6},{SpeedUp:F4},{Eficiencia:F4}";
        }

        public static string CSVHeader()
        {
            return "Modo,NumCores,TiempoTotal,TiempoPromedioPorDia,SpeedUp,Eficiencia";
        }

        public override string ToString()
        {
            return $"{Modo} ({NumCores} cores): {TiempoTotal:F2}s, SpeedUp: {SpeedUp:F2}x, Eficiencia: {Eficiencia:F2}";
        }
    }
}
