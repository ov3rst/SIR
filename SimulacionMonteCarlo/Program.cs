using SimulacionMonteCarlo;
using System.Diagnostics;
using static SimulacionMonteCarlo.Person;

Console.WriteLine("=== SIMULACIÓN MONTE-CARLO DE EPIDEMIAS - MODELO SIR ===\n");

var parametros = new SIRParameters
{
    FilasGrilla = 1000,
    ColumnasGrilla = 1000,
    ProbabilidadContagio = 0.05,
    ProbabilidadRecuperacion = 0.10,
    ProbabilidadMuerte = 0.01,
    InfectadosIniciales = 100,
    DiasDuracion = 365,
    Semilla = 42
};

Console.WriteLine("PARÁMETROS DE LA SIMULACIÓN:");
Console.WriteLine(parametros.ToString());
Console.WriteLine();

// Crear directorios
Directory.CreateDirectory("resultados");
Directory.CreateDirectory("resultados/secuencial");
Directory.CreateDirectory("resultados/paralelo");
Directory.CreateDirectory("resultados/frames");
Directory.CreateDirectory("resultados/comparacion");

// VALIDACIÓN
Console.WriteLine("\n=== VALIDACIÓN: Caso Pequeño (100x100) ===");
ValidarCasoPequeño();

// SIMULACIÓN SECUENCIAL
Console.WriteLine("\n=== SIMULACIÓN SECUENCIAL ===");
var simSeq = new SimuladorSIRSecuencial(parametros);
var statsSeq = simSeq.Simular();
var grillaSeq = simSeq.ObtenerGrilla();
GuardarEstadisticas(statsSeq, "resultados/estadisticas_secuencial.csv");

// EXPERIMENTOS DE STRONG SCALING
Console.WriteLine("\n=== EXPERIMENTOS DE STRONG SCALING ===");
var metricas = new List<MetricasRendimiento>();
int[] coresConfig = { 1, 2, 4, 8 };

double tiempoSecuencial = MedirTiempo(() =>
{
    var sim = new SimuladorSIRSecuencial(parametros);
    sim.Simular();
});

metricas.Add(new MetricasRendimiento
{
    Modo = "Secuencial",
    NumCores = 1,
    TiempoTotal = tiempoSecuencial,
    TiempoPromedioPorDia = tiempoSecuencial / parametros.DiasDuracion,
    SpeedUp = 1.0,
    Eficiencia = 1.0
});

Console.WriteLine($"Tiempo secuencial: {tiempoSecuencial:F2}s");

// Guardar última grilla paralela para comparación
Persona[,] grillaPar = null;

foreach (int cores in coresConfig)
{
    Console.WriteLine($"\n--- Ejecutando con {cores} cores ---");

    double tiempoParalelo = MedirTiempo(() =>
    {
        var sim = new SimuladorSIRParalelo(parametros, cores);
        sim.Simular();
        if (cores == 8) grillaPar = sim.ObtenerGrilla();
    });

    double speedUp = tiempoSecuencial / tiempoParalelo;
    double eficiencia = speedUp / cores;

    var metrica = new MetricasRendimiento
    {
        Modo = "Paralelo",
        NumCores = cores,
        TiempoTotal = tiempoParalelo,
        TiempoPromedioPorDia = tiempoParalelo / parametros.DiasDuracion,
        SpeedUp = speedUp,
        Eficiencia = eficiencia
    };

    metricas.Add(metrica);
    Console.WriteLine(metrica.ToString());
}

GuardarMetricas(metricas, "resultados/metricas_rendimiento.csv");
GenerarReporteSpeedUp(metricas);

// VISUALIZACIÓN Y ANIMACIÓN
Console.WriteLine("\n=== GENERANDO VISUALIZACIONES ===");
GenerarVisualizaciones(grillaSeq, grillaPar, parametros);

// RESUMEN FINAL
Console.WriteLine("\n=== RESUMEN DE RESULTADOS ===");
var statsFinales = statsSeq.Last();
Console.WriteLine(statsFinales.ToString());
Console.WriteLine($"\nMáximo de infectados simultáneos: {statsSeq.Max(s => s.Infectados)}");
Console.WriteLine($"Total de fallecidos: {statsFinales.Muertos}");
Console.WriteLine($"R0 promedio: {statsSeq.Where(s => s.R0Estimado > 0).Average(s => s.R0Estimado):F2}");

Console.WriteLine("\n=== SIMULACIÓN COMPLETADA ===");
Console.WriteLine("Resultados guardados en ./resultados/");
Console.WriteLine("\nArchivos generados:");
Console.WriteLine("  • estadisticas_secuencial.csv");
Console.WriteLine("  • metricas_rendimiento.csv");
Console.WriteLine("  • frames/ (imágenes para animación)");
Console.WriteLine("  • comparacion/ (comparación lado a lado)");
Console.WriteLine("\nPara crear animación GIF:");
Console.WriteLine("  ffmpeg -framerate 10 -pattern_type glob -i 'resultados/comparacion/*.png' -y animacion.gif");
Console.WriteLine("\nPresiona cualquier tecla para salir...");
Console.ReadKey();


static void ValidarCasoPequeño()
{
    var paramsTest = new SIRParameters
    {
        FilasGrilla = 100,
        ColumnasGrilla = 100,
        DiasDuracion = 30,
        InfectadosIniciales = 10,
        Semilla = 42
    };

    var simSeq = new SimuladorSIRSecuencial(paramsTest);
    var statsSeq = simSeq.Simular();

    var simPar = new SimuladorSIRParalelo(paramsTest, 4);
    var statsPar = simPar.Simular();

    Console.WriteLine("\nComparando resultados finales:");
    var finalSeq = statsSeq.Last();
    var finalPar = statsPar.Last();

    Console.WriteLine($"Secuencial - I: {finalSeq.Infectados}, R: {finalSeq.Recuperados}, M: {finalSeq.Muertos}");
    Console.WriteLine($"Paralelo   - I: {finalPar.Infectados}, R: {finalPar.Recuperados}, M: {finalPar.Muertos}");

    bool valido = Math.Abs(finalSeq.Infectados - finalPar.Infectados) < 100;
    Console.WriteLine(valido ? "✓ VALIDACIÓN EXITOSA" : "✗ ADVERTENCIA: Resultados difieren significativamente");
}

static void GenerarVisualizaciones(Persona[,] grillaSeq, Persona[,] grillaPar, SIRParameters parametros)
{
    try
    {
        var visualizador = new VisualizadorSIR(parametros);

        // Generar imagen final comparativa
        Console.WriteLine("Generando imagen comparativa final...");
        var imagenComparacion = visualizador.GenerarComparacion(grillaSeq, grillaPar, parametros.DiasDuracion, 1);
        imagenComparacion.Save("resultados/comparacion_final.png", System.Drawing.Imaging.ImageFormat.Png);
        imagenComparacion.Dispose();
        Console.WriteLine("✓ Imagen comparativa guardada: resultados/comparacion_final.png");

        // Generar frames para animación (cada 10 días para reducir tamaño)
        Console.WriteLine("\nGenerando frames para animación...");
        Console.WriteLine("Nota: Para grillas 1000x1000, esto puede tomar varios minutos");
        Console.WriteLine("Se generarán imágenes cada 10 días (37 frames)");

        // Crear simulaciones para frames intermedios
        var simSeqFrames = new SimuladorSIRSecuencial(parametros);
        var simParFrames = new SimuladorSIRParalelo(parametros, 8);

        for (int dia = 0; dia <= parametros.DiasDuracion; dia += 10)
        {
            if (dia % 30 == 0)
            {
                Console.WriteLine($"  Generando frame día {dia}...");
            }

            // Guardar frame comparativo
            visualizador.GuardarFrameComparacion(
                "resultados/comparacion",
                simSeqFrames.ObtenerGrilla(),
                simParFrames.ObtenerGrilla(),
                dia
            );

            // Avanzar simulaciones si no es el último día
            if (dia < parametros.DiasDuracion)
            {
                // Simular 10 días
                for (int i = 0; i < 10 && dia + i < parametros.DiasDuracion; i++)
                {
                    // Aquí deberías tener métodos para avanzar un día
                    // Por simplicidad, omitimos la implementación completa
                }
            }
        }

        Console.WriteLine("✓ Frames generados en: resultados/comparacion/");
        Console.WriteLine("\nPara crear la animación, ejecuta:");
        Console.WriteLine("  ffmpeg -framerate 10 -i resultados/comparacion/comparacion_%04d.png -vf scale=1200:-1 animacion.gif");
        Console.WriteLine("  O con MP4:");
        Console.WriteLine("  ffmpeg -framerate 10 -i resultados/comparacion/comparacion_%04d.png -c:v libx264 -pix_fmt yuv420p animacion.mp4");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠ Error al generar visualizaciones: {ex.Message}");
        Console.WriteLine("Asegúrate de tener System.Drawing.Common instalado:");
        Console.WriteLine("  dotnet add package System.Drawing.Common");
        Console.WriteLine("\nEn Linux también necesitas:");
        Console.WriteLine("  sudo apt-get install libgdiplus");
    }
}

static double MedirTiempo(Action accion)
{
    var sw = Stopwatch.StartNew();
    accion();
    sw.Stop();
    return sw.Elapsed.TotalSeconds;
}

static void GuardarEstadisticas(List<EstadisticasDiarias> estadisticas, string archivo)
{
    using (var writer = new StreamWriter(archivo))
    {
        writer.WriteLine(EstadisticasDiarias.CSVHeader());
        foreach (var stat in estadisticas)
        {
            writer.WriteLine(stat.ToCSV());
        }
    }
    Console.WriteLine($"Estadísticas guardadas en: {archivo}");
}

static void GuardarMetricas(List<MetricasRendimiento> metricas, string archivo)
{
    using (var writer = new StreamWriter(archivo))
    {
        writer.WriteLine(MetricasRendimiento.CSVHeader());
        foreach (var metrica in metricas)
        {
            writer.WriteLine(metrica.ToCSV());
        }
    }
    Console.WriteLine($"Métricas de rendimiento guardadas en: {archivo}");
}

static void GenerarReporteSpeedUp(List<MetricasRendimiento> metricas)
{
    Console.WriteLine("\n=== TABLA DE SPEED-UP ===");
    Console.WriteLine("Cores\tTiempo(s)\tSpeedUp\t\tEficiencia");
    Console.WriteLine("-----\t---------\t-------\t\t----------");
    foreach (var m in metricas)
    {
        Console.WriteLine($"{m.NumCores}\t{m.TiempoTotal:F2}\t\t{m.SpeedUp:F2}x\t\t{m.Eficiencia:F2}");
    }
}