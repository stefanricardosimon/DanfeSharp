using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DanfeSharp.Graphics;
using DanfeSharp.Modelo;

namespace DanfeSharp.Blocos
{
    /// <summary>
    /// Quadro "Dados dos Produtos / Serviços".
    /// <para>No leiaute da NT 2026.010, o código e a descrição dividem a mesma coluna e os tributos (ICMS, IPI, IBS,
    /// CBS e IS) são agrupados nas colunas bases de cálculo, alíquotas e valores.</para>
    /// <para>No leiaute anterior, cada campo possui a sua coluna e somente o ICMS e o IPI são apresentados.</para>
    /// </summary>
    internal class TabelaProdutosServicos : ElementoBase
    {
        public CabecalhoBloco CabecalhoBloco { get; private set; }
        public Tabela Tabela { get; private set; }
        public DanfeViewModel ViewModel { get; private set; }

        public TabelaProdutosServicos(DanfeViewModel viewModel, Estilo estilo) : base(estilo)
        {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            CabecalhoBloco = new CabecalhoBloco(estilo, "DADOS DOS PRODUTOS / SERVIÇOS");

            Tabela = new Tabela(Estilo);

            if (ViewModel.IsLayoutAnterior)
                MontarLayoutAnterior();
            else
                MontarLayoutReformaTributaria();
        }

        /// <summary>
        /// Tabela do leiaute anterior à NT 2026.010, mantida para a reimpressão de notas antigas.
        /// </summary>
        private void MontarLayoutAnterior()
        {
            var ad = AlinhamentoHorizontal.Direita;
            var ac = AlinhamentoHorizontal.Centro;
            var ae = AlinhamentoHorizontal.Esquerda;

            string cabecalho4 = ViewModel.Emitente.CRT == "3" ? "O/CST" : "O/CSOSN";

            if (ViewModel.IsRetrato)
            {
                Tabela
                .ComColuna(8.5f, ac, "CÓDIGO", "PRODUTO")
                .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(5.6F, ac, "NCM/SH")
                .ComColuna(3.9F, ac, cabecalho4)
                .ComColuna(3.5F, ac, "CFOP")
                .ComColuna(3.25F, ac, "UN")
                .ComColuna(6F, ad, "QUANTI.")
                .ComColuna(6F, ad, "VALOR", "UNIT.")
                .ComColuna(6F, ad, "VALOR", "TOTAL")
                .ComColuna(6F, ad, "B CÁLC", "ICMS")
                .ComColuna(5, ad, "VALOR", "ICMS")
                .ComColuna(5, ad, "VALOR", "IPI")
                .ComColuna(3.5F, ad, "ALIQ.", "ICMS")
                .ComColuna(3.5F, ad, "ALIQ.", "IPI");
            }
            else
            {
                Tabela
                .ComColuna(8.1f, ac, "CÓDIGO PRODUTO")
                .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(5.5F, ac, "NCM/SH")
                .ComColuna(3.1F, ac, cabecalho4)
                .ComColuna(3.1F, ac, "CFOP")
                .ComColuna(3F, ac, "UN")
                .ComColuna(5.25F, ad, "QUANTI.")
                .ComColuna(5.6F, ad, "VALOR UNIT.")
                .ComColuna(5.6F, ad, "VALOR TOTAL")
                .ComColuna(5.6F, ad, "B CÁLC ICMS")
                .ComColuna(5.6F, ad, "VALOR ICMS")
                .ComColuna(5.6F, ad, "VALOR IPI")
                .ComColuna(3F, ad, "ALIQ.", "ICMS")
                .ComColuna(3F, ad, "ALIQ.", "IPI");
            }

            Tabela.AjustarLarguraColunas();

            foreach (var p in ViewModel.Produtos)
            {
                var linha = new List<string>
                {
                    p.Codigo,
                    p.DescricaoCompleta,
                    p.Ncm,
                    p.OCst,
                    p.Cfop.Formatar("N0"),
                    //Comércio Exterior - OMA - NT 2016.001
                    string.Equals(p.Unidade, p.UnidadeTrib) ? p.Unidade : p.Unidade + "\r\n" + p.UnidadeTrib,
                    Equals(p.Quantidade, p.QuantidadeTrib) ? p.Quantidade.Formatar() : p.Quantidade.Formatar() + "\r\n" + p.QuantidadeTrib.Formatar(),
                    Equals(p.ValorUnitario, p.ValorUnitarioTrib) ? p.ValorUnitario.Formatar() : p.ValorUnitario.Formatar() + "\r\n" + p.ValorUnitarioTrib.Formatar(),
                    p.ValorTotal.Formatar(),
                    // No leiaute anterior estes campos não eram anuláveis e a ausência era impressa como 0,00.
                    p.BaseIcms.GetValueOrDefault().Formatar(),
                    p.ValorIcms.GetValueOrDefault().Formatar(),
                    p.ValorIpi.Formatar(),
                    p.AliquotaIcms.GetValueOrDefault().Formatar(),
                    p.AliquotaIpi.Formatar()
                };

                Tabela.AdicionarLinha(linha);
            }
        }

        /// <summary>
        /// Tabela do leiaute da NT 2026.010.
        /// </summary>
        private void MontarLayoutReformaTributaria()
        {
            var ac = AlinhamentoHorizontal.Centro;
            var ae = AlinhamentoHorizontal.Esquerda;

            string rotuloCst = ViewModel.Emitente.CRT == "3" ? "CST" : "CSOSN";

            // A coluna da descrição ocupa o espaço restante.
            if (ViewModel.IsRetrato)
            {
                Tabela
                .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(6.5F, ac, rotuloCst + " /", "CFOP")
                .ComColuna(6.5F, ac, "QTD / UN")
                .ComColuna(6.5F, ac, "VLR UNIT")
                .ComColuna(7F, ac, "VLR TOTAL")
                .ComColuna(12F, ac, "BASES DE CÁLCULO")
                .ComColuna(17.5F, ac, "ALÍQUOTAS")
                .ComColuna(18.5F, ac, "VALOR DOS TRIBUTOS");
            }
            else
            {
                Tabela
                .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(5.5F, ac, rotuloCst + " /", "CFOP")
                .ComColuna(5.5F, ac, "QTD / UN")
                .ComColuna(5.5F, ac, "VLR UNIT")
                .ComColuna(6F, ac, "VLR TOTAL")
                .ComColuna(10.5F, ac, "BASES DE CÁLCULO")
                .ComColuna(14.5F, ac, "ALÍQUOTAS")
                .ComColuna(17.5F, ac, "VALOR DOS TRIBUTOS");
            }

            Tabela.AjustarLarguraColunas();

            foreach (var p in ViewModel.Produtos)
            {
                Tabela.AdicionarLinha(new List<CelulaTabela>
                {
                    CriarCelulaDescricao(p),
                    new CelulaPares()
                        .AdicionarLinha(rotuloCst, string.IsNullOrWhiteSpace(p.OCst) ? null : p.OCst)
                        .AdicionarLinha("CFOP", p.Cfop.ToString()),
                    CriarCelulaQuantidade(p),
                    //Comércio Exterior - OMA - NT 2016.001
                    CriarCelulaValorUnitario(p),
                    CriarCelulaValor(p.ValorTotalComercial ?? p.ValorTotal, p.ValorTotalComercial ?? p.ValorTotal),
                    AdicionarBasesMonofasicas(p, new CelulaPares()
                        .AdicionarLinha("ICMS", Numero(p.BaseIcms))
                        .AdicionarLinha("IBS / CBS", Numero(p.BaseIbsCbs))
                        .AdicionarLinha("IS", Numero(p.BaseIs))
                        .AdicionarLinha(RotuloIsEspecifico("QTD IS", p), p.AliquotaEspecificaIs.HasValue ? p.QuantidadeIs?.Formatar(Formatador.FormatoNumero) : null)
                        .AdicionarLinha("IPI", Numero(p.BaseIpi))),
                    AdicionarMonofasia(p, t => t.PorUnidade ? Reais(t.Aliquota) : Percentual(t.Aliquota), new CelulaPares()
                        .AdicionarLinha("ICMS", Percentual(p.AliquotaIcms), "CBS", Percentual(p.AliquotaCbs))
                        .AdicionarLinha("IBS UF", Percentual(p.AliquotaIbsUf), "IPI", Percentual(p.AliquotaIpi))
                        .AdicionarLinha("IBS MUN", Percentual(p.AliquotaIbsMun), "IS", Percentual(p.AliquotaIs))
                        .AdicionarLinha(RotuloIsEspecifico("IS POR UNIDADE", p), Reais(p.AliquotaEspecificaIs))),
                    AdicionarMonofasia(p, t => Numero(t.Valor), new CelulaPares()
                        .AdicionarLinha("ICMS", Numero(p.ValorIcms), "CBS", Numero(p.ValorCbs))
                        .AdicionarLinha("IBS UF", Numero(p.ValorIbsUf), "IPI", Numero(p.ValorIpi))
                        .AdicionarLinha("IBS MUN", Numero(p.ValorIbsMun), "IS", Numero(p.ValorIs)))
                });
            }
        }

        /// <summary>
        /// Rótulo da tributação do IS por unidade de medida, com a unidade tributável (NT 2026.010, item 4.5). A alíquota
        /// específica é um valor em reais por unidade e não leva o símbolo de percentual.
        /// </summary>
        private static string RotuloIsEspecifico(string rotulo, ProdutoViewModel p)
        {
            return string.IsNullOrWhiteSpace(p.UnidadeIs) ? rotulo : $"{rotulo} ({p.UnidadeIs.Trim()})";
        }

        private static string Numero(double? valor) => valor.HasValue ? valor.Value.Formatar() : null;

        /// <summary>
        /// Alíquota por unidade de medida (ad rem): um valor em reais, sem o símbolo de percentual, com até 4 casas.
        /// </summary>
        private static string Reais(double? valor) => valor.HasValue ? "R$ " + valor.Value.ToString("#,0.00##", Formatador.Cultura) : null;

        /// <summary>
        /// Bases da tributação monofásica: valor na modalidade ad valorem, quantidade na ad rem (NT 2026.010, item 4.4).
        /// </summary>
        private static CelulaPares AdicionarBasesMonofasicas(ProdutoViewModel p, CelulaPares celula)
        {
            // As parcelas UF e município do IBS têm a mesma base, impressa uma única vez.
            foreach (var t in p.TributacaoMonofasica.Where(x => x.Ente != "MUN"))
            {
                if (t.PorUnidade)
                    celula.AdicionarLinha("QTD " + t.Tributo, t.Base?.Formatar(Formatador.FormatoNumero));
                else
                    celula.AdicionarLinha(t.Tributo, Numero(t.Base));
            }

            return celula;
        }

        private static CelulaPares AdicionarMonofasia(ProdutoViewModel p, Func<TributacaoMonofasicaViewModel, string> valor, CelulaPares celula)
        {
            foreach (var t in p.TributacaoMonofasica)
                celula.AdicionarLinha(t.Ente == null ? t.Tributo : $"{t.Tributo} {t.Ente}", valor(t));

            return celula;
        }

        private static string Percentual(double? valor) => valor.HasValue ? valor.Value.Formatar() + "%" : null;

        /// <summary>
        /// Código e descrição na mesma célula. Na base, referências ao NCM e à classificação tributária do IBS/CBS.
        /// </summary>
        private static CelulaTexto CriarCelulaDescricao(ProdutoViewModel p)
        {
            string texto = string.IsNullOrWhiteSpace(p.Codigo) ? p.Descricao : $"{p.Codigo} - {p.Descricao}";

            if (!string.IsNullOrWhiteSpace(p.InformacoesAdicionais))
                texto += "\r\n" + p.InformacoesAdicionais;

            var referencias = new List<string>();

            if (!string.IsNullOrWhiteSpace(p.Ncm))
                referencias.Add($"[NCM {p.Ncm}]");

            if (!string.IsNullOrWhiteSpace(p.ClassificacaoTributariaIbsCbs))
                referencias.Add($"[cClassTrib {p.ClassificacaoTributariaIbsCbs}]");

            return new CelulaTexto(texto)
            {
                Rodape = string.Join(" ", referencias),
                AlinhamentoRodape = AlinhamentoHorizontal.Direita
            };
        }

        /// <summary>
        /// Quantidade e unidade, em linhas separadas. Quando a unidade tributável difere da comercial (Comércio Exterior - OMA - NT 2016.001),
        /// a quantidade e a unidade tributáveis seguem nas linhas seguintes.
        /// </summary>
        private static CelulaTexto CriarCelulaQuantidade(ProdutoViewModel p)
        {
            var linhas = new List<string> { p.Quantidade.Formatar(), p.Unidade };

            if (!string.Equals(p.Unidade, p.UnidadeTrib) || !Equals(p.Quantidade, p.QuantidadeTrib))
            {
                linhas.Add(p.QuantidadeTrib.Formatar());
                linhas.Add(p.UnidadeTrib);
            }

            return new CelulaTexto(string.Join("\r\n", linhas.Where(l => !string.IsNullOrWhiteSpace(l))), AlinhamentoHorizontal.Centro);
        }

        /// <summary>
        /// Valor unitário comercial e, quando a unidade tributável difere da comercial, o valor por unidade tributável.
        /// </summary>
        private static CelulaTexto CriarCelulaValorUnitario(ProdutoViewModel p)
        {
            if (!p.ValorUnitarioComercial.HasValue)
                return CriarCelulaValor(p.ValorUnitario, p.ValorUnitarioTrib);

            double unitario = p.ValorUnitarioComercial.Value;

            if (Equals(p.ValorUnitario, p.ValorUnitarioTrib) || p.QuantidadeTrib == 0)
                return CriarCelulaValor(unitario, unitario);

            return CriarCelulaValor(unitario, unitario * p.Quantidade / p.QuantidadeTrib);
        }

        private static CelulaTexto CriarCelulaValor(double comercial, double tributavel)
        {
            string texto = Equals(comercial, tributavel) ? comercial.Formatar() : comercial.Formatar() + "\r\n" + tributavel.Formatar();
            return new CelulaTexto(texto, AlinhamentoHorizontal.Centro);
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            Tabela.SetPosition(RetanguloTabela.Location);
            Tabela.SetSize(RetanguloTabela.Size);
            Tabela.Draw(gfx);

            CabecalhoBloco.SetPosition(X, Y);
            CabecalhoBloco.Width = Width;
            CabecalhoBloco.Draw(gfx);
        }


        public RectangleF RetanguloTabela => BoundingBox.CutTop(CabecalhoBloco.Height);
        public bool CompletamenteDesenhada => Tabela.LinhaAtual == ViewModel.Produtos.Count;
        public override bool PossuiContono => false;
    }
}
