namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Tributação monofásica do IBS ou da CBS de um item (NT 2026.010, item 4.4).
    /// </summary>
    public class TributacaoMonofasicaViewModel
    {
        /// <summary>
        /// Identificação impressa do tributo. Ex.: "IBS MONO", "CBS MONO RETEN".
        /// </summary>
        public string Tributo { get; set; }

        /// <summary>
        /// Parcela do IBS, "UF" ou "MUN", quando informada separadamente. As parcelas compartilham a mesma base.
        /// </summary>
        public string Ente { get; set; }

        /// <summary>
        /// Base de cálculo: valor na modalidade ad valorem, quantidade na ad rem.
        /// </summary>
        public double? Base { get; set; }

        /// <summary>
        /// Modalidade ad rem: a base é uma quantidade e a alíquota é um valor em reais por unidade de medida.
        /// </summary>
        public bool PorUnidade { get; set; }

        /// <summary>
        /// Alíquota em percentual ou, na modalidade ad rem, em reais por unidade de medida.
        /// </summary>
        public double? Aliquota { get; set; }

        public double? Valor { get; set; }
    }
}
