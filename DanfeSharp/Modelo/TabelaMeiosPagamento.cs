using System.Collections.Generic;

namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Tabela dos meios de pagamento (tag tPag), versão de 04/03/2026 publicada no Portal Nacional da NF-e.
    /// </summary>
    public static class TabelaMeiosPagamento
    {
        /// <summary>
        /// Código do meio de pagamento "Outros", cuja descrição é informada pelo emitente na tag xPag.
        /// </summary>
        public const string CodigoOutros = "99";

        private static readonly Dictionary<string, string> Descricoes = new Dictionary<string, string>
        {
            { "01", "Dinheiro" },
            { "02", "Cheque" },
            { "03", "Cartão de Crédito" },
            { "04", "Cartão de Débito" },
            { "05", "Cartão da Loja (Private Label), Crediário Digital, Outros Crediários" },
            { "10", "Vale Alimentação" },
            { "11", "Vale Refeição" },
            { "12", "Vale Presente" },
            { "13", "Vale Combustível" },
            { "14", "Duplicata Mercantil" },
            { "15", "Boleto Bancário" },
            { "16", "Depósito Bancário" },
            { "17", "Pagamento Instantâneo (PIX) - Dinâmico" },
            { "18", "TED (Transferência Eletrônica Disponível)" },
            { "19", "Programa de fidelidade, Cashback, Crédito Virtual" },
            { "20", "Pagamento Instantâneo (PIX) - Estático" },
            { "21", "Crédito em Loja" },
            { "22", "Pagamento Eletrônico não Informado - falha de hardware do sistema emissor" },
            { "23", "Pagamento Instantâneo (PIX) - Automático" },
            { "24", "TEF - \"Book Transfer\"" },
            { "90", "Sem Pagamento" },
            { "91", "Pagamento Posterior" },
            { CodigoOutros, "Outros" },
        };

        /// <summary>
        /// Obtém a descrição do meio de pagamento.
        /// </summary>
        /// <param name="codigo">Código do meio de pagamento (tPag).</param>
        /// <param name="descricaoInformada">Descrição informada pelo emitente (xPag), usada quando o código é 99.</param>
        /// <returns>A descrição da tabela; para o código 99, a descrição informada, se houver; para um código
        /// desconhecido, o próprio código.</returns>
        public static string ObterDescricao(string codigo, string descricaoInformada = null)
        {
            var c = codigo?.Trim() ?? string.Empty;

            // O XML usa sempre dois dígitos, mas um modelo montado à mão pode trazer "1" no lugar de "01".
            if (c.Length == 1 && char.IsDigit(c[0])) c = "0" + c;

            if (c == CodigoOutros && !string.IsNullOrWhiteSpace(descricaoInformada))
                return descricaoInformada.Trim();

            return Descricoes.TryGetValue(c, out var descricao) ? descricao : c;
        }
    }
}
