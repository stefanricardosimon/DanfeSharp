namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Forma de pagamento da NF-e (grupo detPag).
    /// </summary>
    public class PagamentoViewModel
    {
        /// <summary>
        /// <para>Código do meio de pagamento</para>
        /// <para>Tag tPag</para>
        /// </summary>
        public string Codigo { get; set; }

        /// <summary>
        /// <para>Descrição do meio de pagamento informada pelo emitente, usada quando o código é 99 (Outros)</para>
        /// <para>Tag xPag</para>
        /// </summary>
        public string DescricaoInformada { get; set; }

        /// <summary>
        /// <para>Valor do pagamento</para>
        /// <para>Tag vPag</para>
        /// </summary>
        public double Valor { get; set; }

        /// <summary>
        /// Descrição a ser impressa: a da tabela de meios de pagamento; para o código 99, a descrição informada
        /// (xPag), se houver; para um código desconhecido, o próprio código.
        /// </summary>
        public string Descricao => TabelaMeiosPagamento.ObterDescricao(Codigo, DescricaoInformada);
    }
}
