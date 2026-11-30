namespace DanfeSharp
{
    /// <summary>
    /// Leiaute do DANFE.
    /// </summary>
    public enum LayoutDanfe
    {
        /// <summary>
        /// Escolhe o leiaute pela data de emissão da nota, comparada com
        /// <see cref="Modelo.DanfeViewModel.DataInicioLayoutReformaTributaria"/>.
        /// </summary>
        Automatico,

        /// <summary>
        /// Leiaute anterior à NT 2026.010: bloco único "Cálculo do Imposto", tabela de produtos com uma coluna
        /// por campo e o cálculo do ISSQN na base da página.
        /// </summary>
        Anterior,

        /// <summary>
        /// Leiaute da NT 2026.010 (Reforma Tributária: IBS, CBS e IS).
        /// </summary>
        ReformaTributaria
    }
}
