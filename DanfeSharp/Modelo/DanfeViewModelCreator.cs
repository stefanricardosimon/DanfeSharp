using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using DanfeSharp.Esquemas.NFe;

namespace DanfeSharp.Modelo
{
    public static class DanfeViewModelCreator
    {
        internal const int ModeloNFe = 55;
        internal const int ModeloNFCe = 65;

        public readonly static IEnumerable<FormaEmissao> FormasEmissaoSuportadas = new FormaEmissao[]{ FormaEmissao.Normal, FormaEmissao.ContingenciaDPEC, FormaEmissao.ContingenciaSVCAN, FormaEmissao.ContingenciaSVCRS, FormaEmissao.ContingenciaOffLineNFCe };

        private static EmpresaViewModel CreateEmpresaFrom(Empresa empresa)
        {
            EmpresaViewModel model = new EmpresaViewModel();

            model.RazaoSocial = empresa.xNome;
            model.CnpjCpf = !string.IsNullOrWhiteSpace(empresa.CNPJ) ? empresa.CNPJ : empresa.CPF;

            if (empresa is Destinatario dest)
                model.IdEstrangeiro = dest.idEstrangeiro;
            model.Ie = empresa.IE;
            model.IeSt = empresa.IEST;
            model.Email = empresa.email;

            var end = empresa.Endereco;

            if (end != null)
            {
                model.EnderecoLogadrouro = end.xLgr;
                model.EnderecoNumero = end.nro;
                model.EnderecoBairro = end.xBairro;
                model.Municipio = end.xMun;
                model.EnderecoUf = end.UF;
                model.EnderecoCep = end.CEP;
                model.Telefone = end.fone;
                model.EnderecoComplemento = end.xCpl;
            }

            if (empresa is Emitente)
            {
                var emit = empresa as Emitente;
                model.IM = emit.IM;
                model.CRT = emit.CRT;
                model.NomeFantasia = emit.xFant;
            }

            return model;
        }

        internal static DanfeViewModel CreateFromXmlString(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                return CreateFromXml(Desserializar(doc));
            }
            catch (System.InvalidOperationException e)
            {
                throw new Exception("Não foi possível interpretar o texto Xml.", e);
            }
        }

        /// <summary>
        /// Cria o modelo a partir de um arquivo xml.
        /// </summary>
        /// <param name="caminho"></param>
        /// <returns></returns>
        public static DanfeViewModel CriarDeArquivoXml(string caminho)
        {
            using (StreamReader sr = new StreamReader(caminho, true))
            {
                return CriarDeArquivoXmlInternal(sr);
            }
        }

        /// <summary>
        /// Cria o modelo a partir de um arquivo xml contido num stream.
        /// </summary>
        /// <param name="stream"></param>
        /// <returns>Modelo</returns>
        public static DanfeViewModel CriarDeArquivoXml(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));     

            using (StreamReader sr = new StreamReader(stream, true))
            {
                return CriarDeArquivoXmlInternal(sr);
            }
        }

        /// <summary>
        /// Cria o modelo a partir de uma string xml.
        /// </summary>
        public static DanfeViewModel CriarDeStringXml(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));

            using (StringReader sr = new StringReader(str))
            {
                return CriarDeArquivoXmlInternal(sr);
            }
        }


        private static readonly XmlSerializer SerializerProcNFe = new XmlSerializer(typeof(ProcNFe));
        private static readonly XmlSerializer SerializerNFe = new XmlSerializer(typeof(NFe), new XmlRootAttribute("NFe") { Namespace = Esquemas.Namespaces.NFe });

        /// <summary>
        /// Desserializa uma NF-e processada (raiz nfeProc) ou uma NF-e ainda sem protocolo (raiz NFe), como a emitida em
        /// contingência off-line ou EPEC. No segundo caso, o <see cref="ProcNFe.protNFe"/> fica nulo.
        /// </summary>
        private static ProcNFe Desserializar(XmlDocument doc)
        {
            var raiz = doc.DocumentElement?.LocalName;

            using (TextReader sr = new StringReader(doc.OuterXml))
            {
                if (raiz == "NFe")
                    return new ProcNFe { NFe = (NFe)SerializerNFe.Deserialize(sr) };

                return (ProcNFe)SerializerProcNFe.Deserialize(sr);
            }
        }

        /// <summary>
        /// Obtém a chave de acesso para as mensagens de erro: do protocolo ou, na falta dele, do atributo Id do infNFe.
        /// </summary>
        private static string ObterChaveParaMensagem(XmlDocument doc)
        {
            var chNFe = doc.SelectSingleNode("//*[local-name()='chNFe']")?.InnerText;
            if (!string.IsNullOrWhiteSpace(chNFe)) return chNFe;

            var id = doc.SelectSingleNode("//*[local-name()='infNFe']/@Id")?.Value;
            if (!string.IsNullOrWhiteSpace(id)) return id.StartsWith("NFe") ? id.Substring(3) : id;

            return "(desconhecida)";
        }

        private static DanfeViewModel CriarDeArquivoXmlInternal(TextReader reader)
        {
            //Mostrar a chave de acesso do documento no disparo da exceção.
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(reader.ReadToEnd());
            string chave = ObterChaveParaMensagem(doc);

            try
            {
                return CreateFromXml(Desserializar(doc));
            }
            catch (System.InvalidOperationException e)
            {
                if (e.InnerException is XmlException)
                {
                    XmlException ex = (XmlException)e.InnerException;
                    throw new Exception(string.Format("Não foi possível interpretar o XML de chave " + chave + ". Linha {0}, posição {1}.", ex.LineNumber, ex.LinePosition));
                }

                throw new XmlException("O XML de chave " + chave + " não parece ser uma NF-e processada.", e);
            }
        }

        internal static void ExtrairDatas(DanfeViewModel model, InfNFe infNfe)
        {
            var ide = infNfe.ide;

            if (infNfe.Versao.Maior >= 3)
            {
                if(ide.dhEmi.HasValue) model.DataHoraEmissao = ide.dhEmi?.DateTimeOffsetValue.DateTime;
                if(ide.dhSaiEnt.HasValue) model.DataSaidaEntrada = ide.dhSaiEnt?.DateTimeOffsetValue.DateTime;

                if (model.DataSaidaEntrada.HasValue)
                {
                    model.HoraSaidaEntrada = model.DataSaidaEntrada?.TimeOfDay;
                }
            }
            else
            {
                model.DataHoraEmissao = ide.dEmi;
                model.DataSaidaEntrada = ide.dSaiEnt;

                if (!string.IsNullOrWhiteSpace(ide.hSaiEnt))
                {
                    model.HoraSaidaEntrada = TimeSpan.Parse(ide.hSaiEnt);
                }

            }
        }

        internal static CalculoImpostoViewModel CriarCalculoImpostoViewModel(ICMSTotal i)
        {
            return new CalculoImpostoViewModel()
            {
                ValorAproximadoTributos = i.vTotTrib,
                BaseCalculoIcms = i.vBC,
                ValorIcms = i.vICMS,
                BaseCalculoIcmsSt = i.vBCST,
                ValorIcmsSt = i.vST,
                ValorTotalProdutos = i.vProd,
                ValorFrete = i.vFrete,
                ValorSeguro = i.vSeg,
                Desconto = i.vDesc,
                ValorII = i.vII,
                ValorIpi = i.vIPI,
                ValorPis = i.vPIS,
                ValorCofins = i.vCOFINS,
                OutrasDespesas = i.vOutro,
                ValorTotalNota = i.vNF,
                vFCPUFDest = i.vFCPUFDest,
                vICMSUFDest = i.vICMSUFDest,
                vICMSUFRemet = i.vICMSUFRemet,
                vFCP = i.vFCP,
                vFCPST = i.vFCPST,
                QuantidadeIcmsMonofasico = i.qBCMono,
                ValorIcmsMonofasico = i.vICMSMono,
                QuantidadeIcmsMonofasicoRetencao = i.qBCMonoReten,
                ValorIcmsMonofasicoRetencao = i.vICMSMonoReten
            };
        }

        /// <summary>
        /// Alíquota a ser impressa (NT 2026.010, item 4.3): a efetiva (pAliqEfet) quando o grupo gRed é informado,
        /// caso contrário a alíquota vigente.
        /// </summary>
        private static double? AliquotaExibida(double? aliquotaVigente, ReducaoAliquota gRed)
        {
            return gRed?.pAliqEfet ?? aliquotaVigente;
        }

        /// <summary>
        /// Preenche os dados do IBS, CBS e Imposto Seletivo do item. Grupos ausentes no XML permanecem nulos.
        /// </summary>
        internal static void PreencherReformaTributaria(ProdutoViewModel produto, ProdutoImposto imposto)
        {
            var ibsCbs = imposto.IBSCBS;

            if (ibsCbs != null)
            {
                produto.ClassificacaoTributariaIbsCbs = ibsCbs.cClassTrib;

                var g = ibsCbs.gIBSCBS;

                if (g != null)
                {
                    produto.BaseIbsCbs = g.vBC;

                    if (g.gIBSUF != null)
                    {
                        produto.AliquotaIbsUf = AliquotaExibida(g.gIBSUF.pIBSUF, g.gIBSUF.gRed);
                        produto.ValorIbsUf = g.gIBSUF.vIBSUF;
                    }

                    if (g.gIBSMun != null)
                    {
                        produto.AliquotaIbsMun = AliquotaExibida(g.gIBSMun.pIBSMun, g.gIBSMun.gRed);
                        produto.ValorIbsMun = g.gIBSMun.vIBSMun;
                    }

                    if (g.gCBS != null)
                    {
                        produto.AliquotaCbs = AliquotaExibida(g.gCBS.pCBS, g.gCBS.gRed);
                        produto.ValorCbs = g.gCBS.vCBS;
                    }
                }
            }

            PreencherMonofasia(produto, ibsCbs?.gIBSCBSMono);

            var seletivo = imposto.IS?.Valores;

            if (seletivo != null)
            {
                produto.BaseIs = seletivo.vBCIS;
                // A NT 2026.010 (item 4.3) mantém a alíquota pIS mesmo quando há redução.
                produto.AliquotaIs = seletivo.pIS;
                produto.AliquotaEspecificaIs = seletivo.adRemIS ?? seletivo.pISEspec;
                produto.QuantidadeIs = seletivo.qTrib;
                produto.UnidadeIs = seletivo.uTrib;
                produto.ValorIs = seletivo.vIS;
            }
        }

        /// <summary>
        /// Preenche a tributação monofásica do IBS e da CBS do item, nas modalidades ad rem e ad valorem.
        /// </summary>
        private static void PreencherMonofasia(ProdutoViewModel produto, GrupoIBSCBSMono g)
        {
            if (g == null) return;

            // O próprio grupo contém o gMonoPadrao e os demais no leiaute anterior da NT 2025.002.
            foreach (var m in new[] { g.gIBSMonoAdRem, g.gIBSMonoAdValorem, g.gCBSMonoAdRem, g.gCBSMonoAdValorem, g })
            {
                if (m == null) continue;

                var padrao = m.gMonoPadrao;

                if (padrao != null)
                {
                    var baseMono = padrao.qBCMono ?? padrao.vBCMono;
                    bool porUnidade = padrao.qBCMono.HasValue;

                    if (padrao.pAliqMonoUF.HasValue || padrao.pAliqMonoMun.HasValue)
                    {
                        AdicionarMonofasia(produto, "IBS MONO", "UF", baseMono, porUnidade, padrao.pAliqMonoUF, padrao.vIBSMonoUF);
                        AdicionarMonofasia(produto, "IBS MONO", "MUN", baseMono, porUnidade, padrao.pAliqMonoMun, padrao.vIBSMonoMun);
                    }
                    else
                    {
                        AdicionarMonofasia(produto, "IBS MONO", null, baseMono, porUnidade, padrao.adRemIBS, padrao.vIBSMono);
                    }

                    AdicionarMonofasia(produto, "CBS MONO", null, baseMono, porUnidade, padrao.adRemCBS ?? padrao.pAliqMonoCBS, padrao.vCBSMono);
                }

                var reten = m.gMonoReten;

                if (reten != null)
                {
                    var baseMono = reten.qBCMonoReten ?? reten.vBCMonoReten;
                    bool porUnidade = reten.qBCMonoReten.HasValue;

                    AdicionarMonofasia(produto, "IBS MONO RETEN", null, baseMono, porUnidade, reten.adRemIBSReten ?? reten.pAliqMonoReten, reten.vIBSMonoReten);
                    AdicionarMonofasia(produto, "CBS MONO RETEN", null, baseMono, porUnidade, reten.adRemCBSReten ?? reten.pAliqMonoReten, reten.vCBSMonoReten);
                }

                var ret = m.gMonoRet;

                if (ret != null)
                {
                    AdicionarMonofasia(produto, "IBS MONO RET ANT", null, ret.qBCMonoRet, true, ret.adRemIBSRet, ret.vIBSMonoRet);
                    AdicionarMonofasia(produto, "CBS MONO RET ANT", null, ret.qBCMonoRet, true, ret.adRemCBSRet, ret.vCBSMonoRet);
                }
            }
        }

        /// <summary>
        /// O valor é obrigatório em todos os grupos da monofasia; sem ele, o tributo não consta do grupo.
        /// </summary>
        private static void AdicionarMonofasia(ProdutoViewModel produto, string tributo, string ente, double? baseMono, bool porUnidade, double? aliquota, double? valor)
        {
            if (!valor.HasValue) return;

            produto.TributacaoMonofasica.Add(new TributacaoMonofasicaViewModel
            {
                Tributo = tributo,
                Ente = ente,
                Base = baseMono,
                PorUnidade = porUnidade,
                Aliquota = aliquota,
                Valor = valor
            });
        }

        /// <summary>
        /// Preenche os totais do IBS, CBS e Imposto Seletivo. Grupos ausentes no XML permanecem nulos.
        /// </summary>
        internal static void PreencherTotaisReformaTributaria(CalculoImpostoViewModel c, Total total)
        {
            var ibsCbs = total.IBSCBSTot;

            if (ibsCbs != null)
            {
                c.ValorIbsUf = ibsCbs.gIBS?.gIBSUF?.vIBSUF;
                c.ValorIbsMun = ibsCbs.gIBS?.gIBSMun?.vIBSMun;
                c.ValorCbs = ibsCbs.gCBS?.vCBS;

                var mono = ibsCbs.gMono;

                if (mono != null)
                {
                    c.ValorIbsMonofasico = mono.vIBSMono;
                    c.ValorCbsMonofasica = mono.vCBSMono;
                    c.ValorIbsMonofasicoRetencao = mono.vIBSMonoReten;
                    c.ValorCbsMonofasicaRetencao = mono.vCBSMonoReten;
                }
            }

            c.ValorIs = total.ISTot?.vIS;
        }

        public static DanfeViewModel CreateFromXml(ProcNFe procNfe)
        {
            DanfeViewModel model = new DanfeViewModel();

            var nfe = procNfe.NFe;
            var infNfe = nfe.infNFe;
            var ide = infNfe.ide;
            model.TipoEmissao = ide.tpEmis;

            if (ide.mod != ModeloNFe && ide.mod != ModeloNFCe)
            {
                throw new NotSupportedException("Somente os modelos 55 (NF-e) e 65 (NFC-e) estão implementados.");
            }

            model.ModeloDocumento = ide.mod;

            if(!FormasEmissaoSuportadas.Contains(model.TipoEmissao))
            {
                throw new NotSupportedException($"O tpEmis {ide.tpEmis} não é suportado.");
            }

            // O tpImp decide o formato do documento auxiliar; o chamador pode forçar outro antes de gerar.
            model.TipoImpressao = ide.tpImp;
            model.Orientacao = ide.tpImp == 2 ? Orientacao.Paisagem : Orientacao.Retrato;
            model.Formato = FormatoDoTipoImpressao(ide.mod, ide.tpImp);

            model.IndicadorPresenca = ide.indPres;

            var infProt = procNfe.protNFe?.infProt;

            if (infProt != null)
            {
                model.CodigoStatusReposta = infProt.cStat;
                model.DescricaoStatusReposta = infProt.xMotivo;

                foreach (var msg in infProt.ObterMensagens())
                {
                    model.MensagensSefaz.Add(new MensagemSefazViewModel { Codigo = msg.Key, Mensagem = msg.Value });
                }
            }

            model.TipoAmbiente = (int)ide.tpAmb;
            model.NfNumero = ide.nNF;
            model.NfSerie = ide.serie;
            model.NaturezaOperacao = ide.natOp;
            model.ChaveAcesso = procNfe.NFe.infNFe.Id.Substring(3);
            model.TipoNF = (int)ide.tpNF;

            model.Emitente = CreateEmpresaFrom(infNfe.emit);
            // O destinatário é opcional no DANFE Simplificado Tipo 2 e na NFC-e (consumidor não identificado).
            model.Destinatario = infNfe.dest != null ? CreateEmpresaFrom(infNfe.dest) : new EmpresaViewModel();

            // Local retirada e entrega 
            if (infNfe.retirada != null)
            {
                model.LocalRetirada = CreateLocalRetiradaEntrega(infNfe.retirada);
            }

            if (infNfe.entrega != null)
            {
                model.LocalEntrega = CreateLocalRetiradaEntrega(infNfe.entrega);
            }

            model.NotasFiscaisReferenciadas = ide.NFref.Select(x => x.ToString()).ToList();

            // Informações adicionais de compra
            if (infNfe.compra != null)
            {
                model.Contrato = infNfe.compra.xCont;
                model.NotaEmpenho = infNfe.compra.xNEmp;
                model.Pedido = infNfe.compra.xPed;
            }

            foreach (var det in infNfe.det)
            {
                ProdutoViewModel produto = new ProdutoViewModel();
                produto.Codigo = det.prod.cProd;
                produto.Descricao = det.prod.xProd;
                produto.Ncm = det.prod.NCM;
                produto.Cfop = det.prod.CFOP;
                produto.Unidade = det.prod.uCom;
                produto.Quantidade = det.prod.qCom;
                produto.ValorUnitario = det.prod.vUnCom;
                produto.ValorTotal = det.prod.vProd;
                produto.InformacoesAdicionais = det.infAdProd;
                //Comércio Exterior - OMA - NT 2016.001
                produto.UnidadeTrib = det.prod.uTrib;
                produto.QuantidadeTrib = det.prod.qTrib;
                produto.ValorUnitarioTrib = det.prod.vUnTrib;

                var imposto = det.imposto;

                if (imposto != null)
                {
                    if (imposto.ICMS != null)
                    {
                        var icms = imposto.ICMS.ICMS;

                        if (icms != null)
                        {
                            produto.ValorIcms = icms.vICMS;
                            produto.BaseIcms = icms.vBC;
                            produto.AliquotaIcms = icms.pICMS;
                            produto.OCst = icms.orig + icms.CST + icms.CSOSN;
                        }
                    }

                    if (imposto.IPI != null)
                    {
                        var ipi = imposto.IPI.IPITrib;

                        if (ipi != null)
                        {
                            produto.ValorIpi = ipi.vIPI;
                            produto.AliquotaIpi = ipi.pIPI;
                            produto.BaseIpi = ipi.vBC;
                        }
                    }

                    PreencherReformaTributaria(produto, imposto);
                }

                model.Produtos.Add(produto);
            }

            if (infNfe.cobr != null)
            {
                foreach (var item in infNfe.cobr.dup)
                {
                    DuplicataViewModel duplicata = new DuplicataViewModel();
                    duplicata.Numero = item.nDup;
                    duplicata.Valor = item.vDup;
                    duplicata.Vecimento = item.dVenc;

                    model.Duplicatas.Add(duplicata);
                }
            }

            model.CalculoImposto = CriarCalculoImpostoViewModel(infNfe.total.ICMSTot);
            PreencherTotaisReformaTributaria(model.CalculoImposto, infNfe.total);

            var issqnTotal = infNfe.total.ISSQNtot;

            if (issqnTotal != null)
            {
                var c = model.CalculoIssqn;
                c.InscricaoMunicipal = infNfe.emit.IM;
                c.BaseIssqn = issqnTotal.vBC;
                c.ValorTotalServicos = issqnTotal.vServ;
                c.ValorIssqn = issqnTotal.vISS;
                c.Mostrar = true;
            }

            var transp = infNfe.transp;
            var transportadora = transp.transporta;
            var transportadoraModel = model.Transportadora;

            transportadoraModel.ModalidadeFrete = (int)transp.modFrete;

            if (transp.veicTransp != null)
            {
                transportadoraModel.VeiculoUf = transp.veicTransp.UF;
                transportadoraModel.CodigoAntt = transp.veicTransp.RNTC;
                transportadoraModel.Placa = transp.veicTransp.placa;
            }

            if (transportadora != null)
            {
                transportadoraModel.RazaoSocial = transportadora.xNome;
                transportadoraModel.EnderecoUf = transportadora.UF;
                transportadoraModel.CnpjCpf = !string.IsNullOrWhiteSpace(transportadora.CNPJ) ? transportadora.CNPJ : transportadora.CPF;
                transportadoraModel.EnderecoLogadrouro = transportadora.xEnder;
                transportadoraModel.Municipio = transportadora.xMun;
                transportadoraModel.Ie = transportadora.IE;
            }


            var vol = transp.vol.FirstOrDefault();

            if (vol != null)
            {
                transportadoraModel.QuantidadeVolumes = vol.qVol;
                transportadoraModel.Especie = vol.esp;
                transportadoraModel.Marca = vol.marca;
                transportadoraModel.Numeracao = vol.nVol;
                transportadoraModel.PesoBruto = vol.pesoB;
                transportadoraModel.PesoLiquido = vol.pesoL;
            }


            var infAdic = infNfe.infAdic;
            if (infAdic != null)
            {
                model.InformacoesComplementares = procNfe.NFe.infNFe.infAdic.infCpl;
                model.InformacoesAdicionaisFisco = procNfe.NFe.infNFe.infAdic.infAdFisco;
            }

            // Sem protocolo (NF-e em contingência off-line ou EPEC ainda não autorizada), os campos ficam vazios.
            if (infProt != null && !string.IsNullOrWhiteSpace(infProt.nProt))
            {
                model.ProtocoloNumero = infProt.nProt;
                model.ProtocoloDataHora = infProt.dhRecbto.DateTimeOffsetValue.DateTime;
                model.ProtocoloAutorizacao = string.Format(Formatador.Cultura, "{0} - {1}", infProt.nProt, infProt.dhRecbto.DateTimeOffsetValue.DateTime);
            }

            PreencherPagamentos(model, infNfe);

            if (nfe.infNFeSupl != null)
            {
                model.QrCode = nfe.infNFeSupl.qrCode?.Trim();
                model.UrlConsultaChave = nfe.infNFeSupl.urlChave?.Trim();
            }

            ExtrairDatas(model, infNfe);

            // Depende da data de emissão, dos produtos e dos totais.
            CalculadoraValoresComerciais.Preencher(model, infNfe);

            // Contingências SVC-AN, SVC-RS, EPEC e off-line
            if(model.TipoEmissao != FormaEmissao.Normal)
            {
             
                model.ContingenciaDataHora = ide.dhCont?.DateTimeOffsetValue.DateTime;
                model.ContingenciaJustificativa = ide.xJust;
            }

            return model;
        }

        /// <summary>
        /// Converte o modelo e o tpImp (B21) no formato do documento auxiliar. A NFC-e tem um único formato, o DANFE NFC-e,
        /// inclusive em mensagem eletrônica (tpImp = 5). Os tipos 4 e 5 não se aplicam ao modelo 55 e são tratados como
        /// DANFE normal em retrato.
        /// </summary>
        internal static FormatoDanfe FormatoDoTipoImpressao(int modelo, int tpImp)
        {
            if (modelo == ModeloNFCe) return tpImp == 0 ? FormatoDanfe.SemDanfe : FormatoDanfe.Nfce;

            switch (tpImp)
            {
                case 0: return FormatoDanfe.SemDanfe;
                case 3: return FormatoDanfe.SimplificadoEtiqueta;
                case 6: return FormatoDanfe.SimplificadoTipo2;
                default: return FormatoDanfe.Normal;
            }
        }

        internal static void PreencherPagamentos(DanfeViewModel model, InfNFe infNfe)
        {
            foreach (var pag in infNfe.pag)
            {
                if (pag.detPag.Count > 0)
                {
                    foreach (var det in pag.detPag)
                    {
                        model.Pagamentos.Add(new PagamentoViewModel { Codigo = det.tPag, DescricaoInformada = det.xPag, Valor = det.vPag });
                    }
                }
                // Leiaute 3.10: tPag e vPag diretamente no grupo pag.
                else if (!string.IsNullOrWhiteSpace(pag.tPag))
                {
                    model.Pagamentos.Add(new PagamentoViewModel { Codigo = pag.tPag, Valor = pag.vPag ?? 0 });
                }

                if (pag.vTroco.HasValue)
                    model.ValorTroco = (model.ValorTroco ?? 0) + pag.vTroco.Value;
            }
        }

        private static LocalEntregaRetiradaViewModel CreateLocalRetiradaEntrega(LocalEntregaRetirada local)
        {
            var m = new LocalEntregaRetiradaViewModel()
            {
                NomeRazaoSocial = local.xNome,
                CnpjCpf = !string.IsNullOrWhiteSpace(local.CNPJ) ? local.CNPJ : local.CPF,
                InscricaoEstadual = local.IE,
                Bairro = local.xBairro,
                Municipio = local.xMun,
                Uf = local.UF,
                Cep = local.CEP,
                Telefone = local.fone
            };

            StringBuilder sb = new StringBuilder();
            sb.Append(local.xLgr);

            if (!string.IsNullOrWhiteSpace(local.nro))
            {
                sb.Append(", ").Append(local.nro);
            }

            if (!string.IsNullOrWhiteSpace(local.xCpl))
            {
                sb.Append(" - ").Append(local.xCpl);
            }

            m.Endereco = sb.ToString();

            return m;
        }
    }
}
