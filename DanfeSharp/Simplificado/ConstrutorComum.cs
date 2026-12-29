using System;
using System.Linq;
using System.Text;
using DanfeSharp.Graphics;
using DanfeSharp.Modelo;

namespace DanfeSharp.Simplificado
{
    /// <summary>
    /// Formatação e trechos de leiaute compartilhados pelos formatos simplificados.
    /// </summary>
    internal static class ConstrutorComum
    {
        public const string FormatoDataHora = "dd/MM/yyyy HH:mm:ss";

        public static string Moeda(double valor) => valor.ToString("#,0.00", Formatador.Cultura);
        public static string Moeda(double? valor) => Moeda(valor ?? 0);
        public static string Quantidade(double valor) => valor.ToString("#,0.####", Formatador.Cultura);
        public static string ValorUnitario(double valor) => valor.ToString("#,0.00########", Formatador.Cultura);
        public static string DataHora(DateTime? data) => data.HasValue ? data.Value.ToString(FormatoDataHora, Formatador.Cultura) : string.Empty;

        /// <summary>
        /// Número da NF-e com a máscara 000.000.000.
        /// </summary>
        public static string NumeroNf(int numero) => numero.ToString(Formatador.FormatoNumeroNF, Formatador.Cultura);

        /// <summary>
        /// Indica se o documento é um CPF (11 dígitos).
        /// </summary>
        public static bool IsCpf(string documento)
        {
            var d = new string((documento ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());
            return d.Length == 11;
        }

        /// <summary>
        /// Endereço completo numa linha, sem o país: logradouro, número, complemento, bairro, município, UF e CEP.
        /// </summary>
        public static string EnderecoCompleto(EmpresaViewModel e)
        {
            var sb = new StringBuilder();

            void Adicionar(string separador, string valor)
            {
                if (string.IsNullOrWhiteSpace(valor)) return;
                if (sb.Length > 0) sb.Append(separador);
                sb.Append(valor.Trim());
            }

            Adicionar(", ", e.EnderecoLinha1);
            Adicionar(", ", e.EnderecoBairro);
            Adicionar(", ", Formatador.FormatarMunicipioUf(e.Municipio, e.EnderecoUf));
            if (!string.IsNullOrWhiteSpace(e.EnderecoCep)) Adicionar(", ", "CEP " + Formatador.FormatarCEP(e.EnderecoCep));

            return sb.ToString();
        }

        /// <summary>
        /// Endereço completo de um local de entrega, sem o país.
        /// </summary>
        public static string EnderecoCompleto(LocalEntregaRetiradaViewModel l)
        {
            var partes = new[]
            {
                l.Endereco,
                l.Bairro,
                Formatador.FormatarMunicipioUf(l.Municipio, l.Uf),
                string.IsNullOrWhiteSpace(l.Cep) ? null : "CEP " + Formatador.FormatarCEP(l.Cep)
            };

            return string.Join(", ", partes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));
        }

        /// <summary>
        /// Linha com rótulo à esquerda (com quebra) e valor alinhado à direita.
        /// </summary>
        public static ItemLayout LinhaValor(string rotulo, string valor, Fonte fonteRotulo, Fonte fonteValor)
        {
            return new ColunasLayout(
                Coluna.Proporcional(new TextoLayout(rotulo, fonteRotulo)),
                Coluna.Automatica(new TextoLayout(valor, fonteValor, AlinhamentoHorizontal.Direita)));
        }

        /// <summary>
        /// Título em negrito seguido do valor na mesma linha (com quebra).
        /// </summary>
        public static TextoLayout Campo(string titulo, string valor, Fonte fonteTitulo, Fonte fonteValor, AlinhamentoHorizontal alinhamento = AlinhamentoHorizontal.Esquerda)
        {
            return new TextoLayout(alinhamento, new Trecho(titulo + " ", fonteTitulo), new Trecho(valor ?? string.Empty, fonteValor));
        }

        /// <summary>
        /// Cabeçalho da lista de itens.
        /// </summary>
        public static ItemLayout CabecalhoItens(Fonte fonte)
        {
            return new PilhaLayout(
                new TextoLayout("Código  Descrição", fonte),
                new ColunasLayout(
                    Coluna.Proporcional(new TextoLayout("Qtde  Un  x  Vl. Unit.", fonte)),
                    Coluna.Automatica(new TextoLayout("Vl. Total", fonte, AlinhamentoHorizontal.Direita))));
        }

        /// <summary>
        /// Um item da nota: código e descrição na primeira linha; quantidade, unidade, valor unitário e valor total na segunda.
        /// </summary>
        /// <param name="comTributos">Imprime o preço com IBS, CBS e IS, quando existir, em vez do vUnCom e do vProd.</param>
        public static ItemLayout Item(ProdutoViewModel p, Fonte fonte, bool comTributos)
        {
            double unitario = comTributos ? p.ValorUnitarioComercial ?? p.ValorUnitario : p.ValorUnitario;
            double total = comTributos ? p.ValorTotalComercial ?? p.ValorTotal : p.ValorTotal;

            var descricao = string.IsNullOrWhiteSpace(p.Codigo) ? p.Descricao : $"{p.Codigo.Trim()}  {p.Descricao}";
            var detalhe = $"{Quantidade(p.Quantidade)}  {p.Unidade?.Trim()}  x  {ValorUnitario(unitario)}";

            return new PilhaLayout(
                new TextoLayout(descricao, fonte),
                new ColunasLayout(
                    Coluna.Fixa(new EspacoLayout(0), 2),
                    Coluna.Proporcional(new TextoLayout(detalhe, fonte)),
                    Coluna.Automatica(new TextoLayout(Moeda(total), fonte, AlinhamentoHorizontal.Direita))));
        }
    }
}
