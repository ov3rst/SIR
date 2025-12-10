#!/usr/bin/env python3
"""
Script de análisis y visualización de resultados de la simulación SIR
Genera gráficas de speed-up, curvas epidémicas y análisis de escalabilidad
Requiere: pandas, matplotlib, seaborn, numpy
Instalar con: pip install pandas matplotlib seaborn numpy
"""

import pandas as pd
import matplotlib.pyplot as plt
import seaborn as sns
import numpy as np
from pathlib import Path
import sys

# Configuración de estilo
sns.set_style("whitegrid")
plt.rcParams['figure.figsize'] = (12, 8)
plt.rcParams['font.size'] = 10

def cargar_datos():
    """Carga los archivos CSV generados por la simulación"""
    base_path = Path("resultados")
    
    try:
        stats_df = pd.read_csv(base_path / "estadisticas_secuencial.csv")
        perf_df = pd.read_csv(base_path / "metricas_rendimiento.csv")
        return stats_df, perf_df
    except FileNotFoundError as e:
        print(f"❌ Error: No se encontró el archivo {e.filename}")
        print("   Asegúrate de ejecutar primero la simulación en C#")
        sys.exit(1)

def graficar_curvas_sir(stats_df):
    """Genera gráfica de curvas SIR clásicas"""
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(15, 6))
    
    # Curvas S-I-R-M
    ax1.plot(stats_df['Dia'], stats_df['Susceptibles'], 
             label='Susceptibles', color='blue', linewidth=2)
    ax1.plot(stats_df['Dia'], stats_df['Infectados'], 
             label='Infectados', color='red', linewidth=2)
    ax1.plot(stats_df['Dia'], stats_df['Recuperados'], 
             label='Recuperados', color='green', linewidth=2)
    ax1.plot(stats_df['Dia'], stats_df['Muertos'], 
             label='Muertos', color='black', linewidth=2)
    
    ax1.set_xlabel('Días')
    ax1.set_ylabel('Población')
    ax1.set_title('Evolución del Modelo SIR', fontsize=14, fontweight='bold')
    ax1.legend()
    ax1.grid(True, alpha=0.3)
    
    # R0 estimado
    r0_filtered = stats_df[stats_df['R0Estimado'] > 0]
    if len(r0_filtered) > 0:
        ax2.plot(r0_filtered['Dia'], r0_filtered['R0Estimado'], 
                 color='purple', linewidth=2)
        ax2.axhline(y=1.0, color='red', linestyle='--', 
                    label='R₀ = 1 (umbral epidémico)', linewidth=2)
        ax2.set_xlabel('Días')
        ax2.set_ylabel('R₀ Estimado')
        ax2.set_title('Número Reproductivo Básico Efectivo', fontsize=14, fontweight='bold')
        ax2.legend()
        ax2.grid(True, alpha=0.3)
        ax2.set_ylim(0, max(r0_filtered['R0Estimado'].max() * 1.1, 2.0))
    
    plt.tight_layout()
    plt.savefig('resultados/curvas_sir.png', dpi=300, bbox_inches='tight')
    print("✓ Gráfica de curvas SIR guardada en: resultados/curvas_sir.png")
    plt.close()

def graficar_speedup(perf_df):
    """Genera gráfica de speed-up y eficiencia"""
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(15, 6))
    
    cores = perf_df['NumCores']
    speedup = perf_df['SpeedUp']
    
    # Speed-up
    ax1.plot(cores, speedup, 'o-', markersize=12, 
             linewidth=3, label='Speed-up Real', color='#2E86AB')
    ax1.plot(cores, cores, '--', linewidth=2, 
             label='Speed-up Ideal (lineal)', color='#E63946')
    
    ax1.set_xlabel('Número de Cores', fontsize=12)
    ax1.set_ylabel('Speed-up', fontsize=12)
    ax1.set_title('Strong Scaling: Speed-up vs. Cores', fontsize=14, fontweight='bold')
    ax1.legend(fontsize=11)
    ax1.grid(True, alpha=0.3)
    ax1.set_xticks(cores)
    
    # Anotar valores
    for c, s in zip(cores, speedup):
        ax1.annotate(f'{s:.2f}x', xy=(c, s), 
                     xytext=(0, 10), textcoords='offset points',
                     ha='center', fontsize=10, fontweight='bold')
    
    # Eficiencia
    eficiencia = perf_df['Eficiencia'] * 100
    
    ax2.plot(cores, eficiencia, 'o-', markersize=12, 
             linewidth=3, color='#06A77D')
    ax2.axhline(y=100, color='red', linestyle='--', 
                label='Eficiencia ideal (100%)', linewidth=2)
    ax2.set_xlabel('Número de Cores', fontsize=12)
    ax2.set_ylabel('Eficiencia (%)', fontsize=12)
    ax2.set_title('Eficiencia Paralela', fontsize=14, fontweight='bold')
    ax2.legend(fontsize=11)
    ax2.grid(True, alpha=0.3)
    ax2.set_xticks(cores)
    ax2.set_ylim(0, 110)
    
    # Anotar valores
    for c, e in zip(cores, eficiencia):
        ax2.annotate(f'{e:.1f}%', xy=(c, e), 
                     xytext=(0, 10), textcoords='offset points',
                     ha='center', fontsize=10, fontweight='bold')
    
    plt.tight_layout()
    plt.savefig('resultados/speedup_analisis.png', dpi=300, bbox_inches='tight')
    print("✓ Gráfica de speed-up guardada en: resultados/speedup_analisis.png")
    plt.close()

def graficar_tiempos(perf_df):
    """Genera gráfica de barras de tiempos de ejecución"""
    fig, ax = plt.subplots(figsize=(10, 6))
    
    cores = perf_df['NumCores']
    tiempos = perf_df['TiempoTotal']
    
    colors = ['#E63946' if m == 'Secuencial' else '#2E86AB' 
              for m in perf_df['Modo']]
    
    bars = ax.bar(range(len(cores)), tiempos, color=colors, alpha=0.8, edgecolor='black')
    
    ax.set_xlabel('Configuración', fontsize=12)
    ax.set_ylabel('Tiempo de Ejecución (segundos)', fontsize=12)
    ax.set_title('Tiempo de Ejecución por Configuración', fontsize=14, fontweight='bold')
    ax.set_xticks(range(len(cores)))
    ax.set_xticklabels([f'{c} core{"s" if c > 1 else ""}' 
                        for c in cores])
    ax.grid(True, alpha=0.3, axis='y')
    
    # Anotar valores
    for bar, t in zip(bars, tiempos):
        height = bar.get_height()
        ax.text(bar.get_x() + bar.get_width()/2., height,
                f'{t:.2f}s',
                ha='center', va='bottom', fontweight='bold', fontsize=10)
    
    plt.tight_layout()
    plt.savefig('resultados/tiempos_ejecucion.png', dpi=300, bbox_inches='tight')
    print("✓ Gráfica de tiempos guardada en: resultados/tiempos_ejecucion.png")
    plt.close()

def analizar_amdahl(perf_df):
    """Analiza y grafica la Ley de Amdahl"""
    speedup_real = perf_df['SpeedUp'].values
    cores = perf_df['NumCores'].values
    
    def speedup_amdahl(n, f_p):
        f_s = 1 - f_p
        return 1 / (f_s + f_p / n)
    
    # Probar diferentes fracciones paralelas
    f_p_values = np.linspace(0.8, 1.0, 50)
    errors = []
    
    for f_p in f_p_values:
        predicted = [speedup_amdahl(n, f_p) for n in cores]
        error = np.mean((np.array(predicted) - speedup_real) ** 2)
        errors.append(error)
    
    best_f_p = f_p_values[np.argmin(errors)]
    
    # Graficar
    fig, ax = plt.subplots(figsize=(10, 6))
    
    cores_range = np.linspace(1, 16, 100)
    speedup_predicted = [speedup_amdahl(n, best_f_p) for n in cores_range]
    
    ax.plot(cores_range, speedup_predicted, '--', 
            label=f'Ley de Amdahl (f_p={best_f_p:.2%})', 
            color='#F4A261', linewidth=3)
    ax.plot(cores, speedup_real, 'o', markersize=14, 
            label='Speed-up Medido', color='#2E86AB')
    ax.plot(cores_range, cores_range, ':', 
            label='Ideal (lineal)', color='gray', linewidth=2)
    
    ax.set_xlabel('Número de Cores', fontsize=12)
    ax.set_ylabel('Speed-up', fontsize=12)
    ax.set_title(f'Análisis según Ley de Amdahl\n(Fracción Paralela: {best_f_p:.1%})', 
                 fontsize=14, fontweight='bold')
    ax.legend(fontsize=11)
    ax.grid(True, alpha=0.3)
    ax.set_xlim(0, 17)
    
    plt.tight_layout()
    plt.savefig('resultados/amdahl_analysis.png', dpi=300, bbox_inches='tight')
    print(f"✓ Análisis de Amdahl guardado en: resultados/amdahl_analysis.png")
    print(f"  Fracción paralela estimada: {best_f_p:.1%}")
    plt.close()

def generar_reporte_estadistico(stats_df, perf_df):
    """Genera resumen estadístico completo"""
    print("\n" + "="*60)
    print("RESUMEN ESTADÍSTICO DE LA SIMULACIÓN")
    print("="*60)
    
    pico_infectados = stats_df['Infectados'].max()
    dia_pico = stats_df.loc[stats_df['Infectados'].idxmax(), 'Dia']
    
    final = stats_df.iloc[-1]
    
    print(f"\n📊 Estadísticas Epidemiológicas:")
    print(f"  • Población total: {final['TotalPoblacion']:,}")
    print(f"  • Pico de infectados: {pico_infectados:,} (Día {dia_pico})")
    print(f"  • Susceptibles finales: {final['Susceptibles']:,}")
    print(f"  • Recuperados totales: {final['Recuperados']:,}")
    print(f"  • Fallecidos totales: {final['Muertos']:,}")
    
    if (final['Recuperados'] + final['Muertos']) > 0:
        tasa_mort = final['Muertos'] / (final['Recuperados'] + final['Muertos']) * 100
        print(f"  • Tasa de mortalidad: {tasa_mort:.2f}%")
    
    r0_values = stats_df[stats_df['R0Estimado'] > 0]['R0Estimado']
    if len(r0_values) > 0:
        r0_mean = r0_values.mean()
        r0_max = r0_values.max()
        
        print(f"\n🦠 Métricas de Transmisión:")
        print(f"  • R₀ promedio: {r0_mean:.2f}")
        print(f"  • R₀ máximo: {r0_max:.2f}")
    
    dias_activo = stats_df[stats_df['Infectados'] > 0].shape[0]
    print(f"  • Duración del brote: {dias_activo} días")
    
    print(f"\n⚡ Rendimiento Computacional:")
    mejor_speedup = perf_df['SpeedUp'].max()
    cores_mejor = perf_df.loc[perf_df['SpeedUp'].idxmax(), 'NumCores']
    print(f"  • Mejor speed-up: {mejor_speedup:.2f}x ({cores_mejor} cores)")
    print(f"  • Eficiencia máxima: {perf_df['Eficiencia'].max():.2%}")
    
    print("\n" + "="*60)

def main():
    """Función principal"""
    print("🔬 ANÁLISIS DE RESULTADOS - SIMULACIÓN SIR PARALELA")
    print("="*60)
    
    # Cargar datos
    print("\n📁 Cargando datos...")
    stats_df, perf_df = cargar_datos()
    print(f"  ✓ Estadísticas: {len(stats_df)} días")
    print(f"  ✓ Métricas de rendimiento: {len(perf_df)} configuraciones")
    
    # Generar visualizaciones
    print("\n📊 Generando gráficas...")
    graficar_curvas_sir(stats_df)
    graficar_speedup(perf_df)
    graficar_tiempos(perf_df)
    analizar_amdahl(perf_df)
    
    # Reporte estadístico
    generar_reporte_estadistico(stats_df, perf_df)
    
    print("\n✅ Análisis completado exitosamente!")
    print("\nArchivos generados:")
    print("  • resultados/curvas_sir.png")
    print("  • resultados/speedup_analisis.png")
    print("  • resultados/tiempos_ejecucion.png")
    print("  • resultados/amdahl_analysis.png")

if __name__ == "__main__":
    main()
