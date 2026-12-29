using System;
using System.Collections.Generic;

namespace DanfeSharp.Modelo
{
    public class ProdutoViewModel
    {
        /// <summary>
        /// <para>Código do produto ou serviço</para>
        /// <para>Tag cProd</para>
        /// </summary>
        public string Codigo { get; set; }

        /// <summary>
        /// <para>Informações Adicionais do Produto</para>
        /// <para>Tag infAdProd</para>
        /// </summary>
        public string InformacoesAdicionais { get; set; }

        /// <summary>
        /// <para>Descrição do produto ou serviço</para>
        /// <para>Tag xProd</para>
        /// </summary>
        public string Descricao { get; set; }

        /// <summary>
        /// <para>Código NCM com 8 dígitos ou 2 dígitos (gênero)</para>
        /// <para>Tag NCM</para>
        /// </summary>
        public string Ncm { get; set; }

        /// <summary>
        /// <para>Origem da mercadoria + Tributação do ICMS</para>
        /// <para>Tag orig e CST</para>
        /// </summary>
        public string OCst { get; set; }

        /// <summary>
        /// <para>Código Fiscal de Operações e Prestações</para>
        /// <para>Tag CFOP</para>
        /// </summary>
        public int Cfop { get; set; }

        /// <summary>
        /// <para>Unidade Comercial</para>
        /// <para>Tag uCom</para>
        /// </summary>
        public string Unidade { get; set; }

        /// <summary>
        /// <para>Quantidade Comercial</para>
        /// <para>Tag qCom</para>
        /// </summary>
        public double Quantidade { get; set; }

        /// <summary>
        /// <para>Valor Unitário de Comercialização</para>
        /// <para>Tag vUnCom</para>
        /// </summary>
        public double ValorUnitario { get; set; }

        /// <summary>
        /// <para>Valor Total Bruto dos Produtos ou Serviços</para>
        /// <para>Tag vProd</para>
        /// </summary>
        public double ValorTotal { get; set; }

        /// <summary>
        /// <para>Valor unitário comercial, com IBS, CBS e IS, impresso em "VLR UNIT" (NT 2026.010 v1.10, item 4.8).</para>
        /// <para>É calculado ao ler o XML de notas emitidas a partir de 01/03/2027. Pode ser substituído pelo preço anunciado ao
        /// adquirente. Quando nulo, é impresso o <see cref="ValorUnitario"/>.</para>
        /// </summary>
        public double? ValorUnitarioComercial { get; set; }

        /// <summary>
        /// <para>Valor total comercial, com IBS, CBS e IS, impresso em "VLR TOTAL" (NT 2026.010 v1.10, item 4.9).</para>
        /// <para>Quando nulo, é impresso o <see cref="ValorTotal"/>.</para>
        /// </summary>
        public double? ValorTotalComercial { get; set; }

        /// <summary>
        /// <para>Valor da BC do ICMS</para>
        /// <para>Tag vBC</para>
        /// </summary>
        public double? BaseIcms { get; set; }

        /// <summary>
        /// <para>Valor do ICMS</para>
        /// <para>Tag vICMS</para>
        /// </summary>
        public double? ValorIcms { get; set; }

        /// <summary>
        /// <para>Alíquota do imposto</para>
        /// <para>Tag pICMS</para>
        /// </summary>
        public double? AliquotaIcms { get; set; }

        /// <summary>
        /// <para>Valor do IPI</para>
        /// <para>Tag vIPI</para>
        /// </summary>
        public double? ValorIpi { get; set; }

        /// <summary>
        /// <para>Alíquota do IPI</para>
        /// <para>Tag pIPI</para>
        /// </summary>
        public double? AliquotaIpi { get; set; }

        /// <summary>
        /// <para>Valor da BC do IPI</para>
        /// <para>Tag vBC do grupo IPITrib</para>
        /// </summary>
        public double? BaseIpi { get; set; }

        #region Reforma Tributária (NT 2025.002 / NT 2026.010)

        /// <summary>
        /// <para>Código de Classificação Tributária do IBS e CBS</para>
        /// <para>Tag cClassTrib (UB14)</para>
        /// </summary>
        public string ClassificacaoTributariaIbsCbs { get; set; }

        /// <summary>
        /// <para>Base de cálculo do IBS e da CBS</para>
        /// <para>Tag vBC do grupo gIBSCBS (UB16)</para>
        /// </summary>
        public double? BaseIbsCbs { get; set; }

        /// <summary>
        /// <para>Alíquota do IBS da UF. É a alíquota efetiva (pAliqEfet) quando existe redução de alíquota, caso contrário a alíquota vigente (pIBSUF).</para>
        /// </summary>
        public double? AliquotaIbsUf { get; set; }

        /// <summary>
        /// <para>Valor do IBS da UF</para>
        /// <para>Tag vIBSUF (UB35)</para>
        /// </summary>
        public double? ValorIbsUf { get; set; }

        /// <summary>
        /// <para>Alíquota do IBS do Município. É a alíquota efetiva (pAliqEfet) quando existe redução de alíquota, caso contrário a alíquota vigente (pIBSMun).</para>
        /// </summary>
        public double? AliquotaIbsMun { get; set; }

        /// <summary>
        /// <para>Valor do IBS do Município</para>
        /// <para>Tag vIBSMun (UB54)</para>
        /// </summary>
        public double? ValorIbsMun { get; set; }

        /// <summary>
        /// <para>Alíquota da CBS. É a alíquota efetiva (pAliqEfet) quando existe redução de alíquota, caso contrário a alíquota vigente (pCBS).</para>
        /// </summary>
        public double? AliquotaCbs { get; set; }

        /// <summary>
        /// <para>Valor da CBS</para>
        /// <para>Tag vCBS (UB67)</para>
        /// </summary>
        public double? ValorCbs { get; set; }

        /// <summary>
        /// <para>Base de cálculo do Imposto Seletivo</para>
        /// <para>Tag vBCIS (UB05)</para>
        /// </summary>
        public double? BaseIs { get; set; }

        /// <summary>
        /// <para>Alíquota percentual (ad valorem) do Imposto Seletivo</para>
        /// <para>Tag pIS (UB06)</para>
        /// </summary>
        public double? AliquotaIs { get; set; }

        /// <summary>
        /// <para>Alíquota específica (ad rem) do Imposto Seletivo, em R$ por unidade tributável</para>
        /// <para>Tag adRemIS (UB07)</para>
        /// </summary>
        public double? AliquotaEspecificaIs { get; set; }

        /// <summary>
        /// <para>Quantidade tributável do Imposto Seletivo, base da alíquota específica</para>
        /// <para>Tag qTrib do grupo do IS (UB10)</para>
        /// </summary>
        public double? QuantidadeIs { get; set; }

        /// <summary>
        /// <para>Unidade tributável do Imposto Seletivo</para>
        /// <para>Tag uTrib do grupo do IS (UB09)</para>
        /// </summary>
        public string UnidadeIs { get; set; }

        /// <summary>
        /// <para>Valor do Imposto Seletivo</para>
        /// <para>Tag vIS (UB11)</para>
        /// </summary>
        public double? ValorIs { get; set; }

        /// <summary>
        /// Tributação monofásica do IBS e da CBS (grupo gIBSCBSMono, UB84). Vazia quando não informada.
        /// </summary>
        public List<TributacaoMonofasicaViewModel> TributacaoMonofasica { get; set; } = new List<TributacaoMonofasicaViewModel>();

        #endregion

        /// <summary>
        /// <para>Valor aproximado total de tributos federais, estaduais e municipais. [NT2013.003]</para>
        /// <para>Tag vTotTrib</para>
        /// </summary>
        public double? ValorAproximadoTributos { get; set; }

        public ProdutoViewModel()
        {
            AliquotaIpi = null;
            ValorIpi = null;
        }

        public string DescricaoCompleta
        {
            get
            {
                string descriCaoCompleta = Descricao;

                if (!string.IsNullOrWhiteSpace(InformacoesAdicionais))
                {
                    descriCaoCompleta += "\r\n" + InformacoesAdicionais;
                }
                
                return descriCaoCompleta;
            }
        }

        //Comércio Exterior - OMA - NT 2016.001
        public string UnidadeTrib { get; set; }
        public double QuantidadeTrib { get; set; }
        public double ValorUnitarioTrib { get; set; }
    }
}
