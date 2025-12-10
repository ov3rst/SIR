namespace SimulacionMonteCarlo
{
    public class EstadisticasDiarias
    {
        public int Dia { get; set; }
        public int Susceptibles { get; set; }
        public int Infectados { get; set; }
        public int Recuperados { get; set; }
        public int Muertos { get; set; }
        public int NuevosInfectados { get; set; }
        public double R0Estimado { get; set; }

        public int TotalPoblacion => Susceptibles + Infectados + Recuperados + Muertos;

        public string ToCSV()
        {
            return $"{Dia},{Susceptibles},{Infectados},{Recuperados},{Muertos},{NuevosInfectados},{R0Estimado:F4}";
        }

        public static string CSVHeader()
        {
            return "Dia,Susceptibles,Infectados,Recuperados,Muertos,NuevosInfectados,R0Estimado";
        }

        public override string ToString()
        {
            return $"Día {Dia}: S={Susceptibles}, I={Infectados}, R={Recuperados}, M={Muertos}, " +
                   $"Nuevos={NuevosInfectados}, R0={R0Estimado:F2}";
        }
    }
}
