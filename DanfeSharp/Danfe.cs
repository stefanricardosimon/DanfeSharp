using System;
using System.Collections.Generic;
using DanfeSharp.Blocos;
using org.pdfclown.documents;
using org.pdfclown.documents.contents.fonts;
using org.pdfclown.files;
using DanfeSharp.Modelo;
using DanfeSharp.Simplificado;

namespace DanfeSharp
{
    public class Danfe : IDisposable
    {
        public DanfeViewModel ViewModel { get; private set; }

        /// <summary>
        /// Opções dos formatos simplificados (Etiqueta e Tipo 2) e do DANFE NFC-e. Ignoradas no DANFE normal.
        /// </summary>
        public DanfeOpcoesSimplificado OpcoesSimplificado { get; private set; }
        public File File { get; private set; }
        internal Document PdfDocument { get; private set; }

        internal BlocoCanhoto Canhoto { get; private set; }
        internal BlocoIdentificacaoEmitente IdentificacaoEmitente { get; private set; }

        internal List<BlocoBase> _Blocos;
        internal Estilo EstiloPadrao { get; private set; }

        internal List<DanfePagina> Paginas { get; private set; }

        private StandardType1Font _FonteRegular;
        private StandardType1Font _FonteNegrito;
        private StandardType1Font _FonteItalico;
        private StandardType1Font.FamilyEnum _FonteFamilia;

        private bool _FoiGerado;

        private org.pdfclown.documents.contents.xObjects.XObject _LogoObject = null;

        /// <summary>
        /// Cria o DANFE no formato definido por <see cref="DanfeViewModel.Formato"/> (ao ler o XML, o do tpImp).
        /// </summary>
        public Danfe(DanfeViewModel viewModel) : this(viewModel, null)
        {
        }

        /// <summary>
        /// Cria o DANFE no formato definido por <see cref="DanfeViewModel.Formato"/> (ao ler o XML, o do tpImp), com
        /// opções para os formatos simplificados.
        /// </summary>
        /// <param name="viewModel">Modelo do DANFE.</param>
        /// <param name="opcoesSimplificado">Opções dos formatos simplificados; se nulo, são usados os padrões.</param>
        public Danfe(DanfeViewModel viewModel, DanfeOpcoesSimplificado opcoesSimplificado)
        {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            OpcoesSimplificado = opcoesSimplificado ?? new DanfeOpcoesSimplificado();
            ValidarFormato();

            _Blocos = new List<BlocoBase>();
            File = new File();
            PdfDocument = File.Document;

            // De acordo com o item 7.7, a fonte do DANFE normal deve ser Times New Roman ou Courier New. Os formatos
            // simplificados não têm essa exigência e usam Helvetica, mais legível em tamanhos pequenos e em bobina.
            _FonteFamilia = IsSimplificado ? StandardType1Font.FamilyEnum.Helvetica : StandardType1Font.FamilyEnum.Times;
            _FonteRegular = new StandardType1Font(PdfDocument, _FonteFamilia, false, false);
            _FonteNegrito = new StandardType1Font(PdfDocument, _FonteFamilia, true, false);
            _FonteItalico = new StandardType1Font(PdfDocument, _FonteFamilia, false, true);

            EstiloPadrao = CriarEstilo();

            Paginas = new List<DanfePagina>();
            _FoiGerado = false;

            if (IsSimplificado)
            {
                AdicionarMetadata();
                return;
            }

            Canhoto = CriarBloco<BlocoCanhoto>();
            IdentificacaoEmitente = AdicionarBloco<BlocoIdentificacaoEmitente>();  
            AdicionarBloco<BlocoDestinatarioRemetente>();

            if (ViewModel.LocalRetirada != null && ViewModel.ExibirBlocoLocalRetirada)
                AdicionarBloco<BlocoLocalRetirada>();

            if (ViewModel.LocalEntrega != null && ViewModel.ExibirBlocoLocalEntrega)
                AdicionarBloco<BlocoLocalEntrega>();

            if (ViewModel.Duplicatas.Count > 0)
                AdicionarBloco<BlocoDuplicataFatura>();

            var estiloTotais = ViewModel.Orientacao == Orientacao.Paisagem ? EstiloPadrao : CriarEstilo(4.75F);

            if (ViewModel.IsLayoutAnterior)
            {
                // Leiaute anterior à NT 2026.010: bloco único de cálculo do imposto e o ISSQN na base da página.
                AdicionarBloco<BlocoCalculoImposto>(estiloTotais);
                AdicionarBloco<BlocoTransportador>();
                AdicionarBloco<BlocoDadosAdicionais>(CriarEstilo(tFonteCampoConteudo: 8));

                if (ViewModel.CalculoIssqn.Mostrar)
                    AdicionarBloco<BlocoCalculoIssqn>();
            }
            else
            {
                // NT 2026.010: os totais são divididos em três blocos e o cálculo do ISSQN passa a ficar entre eles e o transportador.
                AdicionarBloco<BlocoTotalProdutosNota>(estiloTotais);
                AdicionarBloco<BlocoTotalIcmsIpi>(estiloTotais);
                AdicionarBloco<BlocoTotalIbsCbsIs>(estiloTotais);

                if (ViewModel.CalculoIssqn.Mostrar)
                    AdicionarBloco<BlocoCalculoIssqn>();

                AdicionarBloco<BlocoTransportador>();
                AdicionarBloco<BlocoDadosAdicionais>(CriarEstilo(tFonteCampoConteudo: 8));
            }

            AdicionarMetadata();

            _FoiGerado = false;
        }
        
        public void AdicionarLogoImagem(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            var img = org.pdfclown.documents.contents.entities.Image.Get(stream);
            if (img == null) throw new InvalidOperationException("O logotipo não pode ser carregado, certifique-se que a imagem esteja no formato JPEG não progressivo.");
            _LogoObject = img.ToXObject(PdfDocument);
        }

        public void AdicionarLogoPdf(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            using (var pdfFile = new org.pdfclown.files.File(new org.pdfclown.bytes.Stream(stream)))
            {
                _LogoObject = pdfFile.Document.Pages[0].ToXObject(PdfDocument);
            }
        }

        public void AdicionarLogoImagem(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));

            using(var fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read))
            {
                AdicionarLogoImagem(fs);
            }
        }

        public void AdicionarLogoPdf(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));

            using (var fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read))
            {
                AdicionarLogoPdf(fs);
            }
        }

        /// <summary>
        /// Indica se o formato a ser gerado é um dos simplificados ou o DANFE NFC-e, que usam as <see cref="OpcoesSimplificado"/>.
        /// </summary>
        public bool IsSimplificado => ViewModel.Formato == FormatoDanfe.SimplificadoEtiqueta || IsCupom;

        /// <summary>
        /// Indica se o formato tem o leiaute em divisões do DANFE NFC-e, seguido também pelo DANFE Simplificado Tipo 2.
        /// </summary>
        private bool IsCupom => ViewModel.Formato == FormatoDanfe.SimplificadoTipo2 || ViewModel.Formato == FormatoDanfe.Nfce;

        /// <summary>
        /// Valida as condições que impedem a geração, mesmo quando o formato é forçado.
        /// </summary>
        private void ValidarFormato()
        {
            bool isNfce = ViewModel.ModeloDocumento == DanfeViewModelCreator.ModeloNFCe;

            if (isNfce && ViewModel.Formato != FormatoDanfe.Nfce && ViewModel.Formato != FormatoDanfe.SemDanfe)
                throw new InvalidOperationException($"A NFC-e (modelo 65) só pode ser impressa no formato {nameof(FormatoDanfe)}.{nameof(FormatoDanfe.Nfce)}.");

            if (!isNfce && ViewModel.ModeloDocumento.HasValue && ViewModel.Formato == FormatoDanfe.Nfce)
                throw new InvalidOperationException("O DANFE NFC-e só pode representar a NFC-e (modelo 65).");

            switch (ViewModel.Formato)
            {
                case FormatoDanfe.SemDanfe:
                    throw new InvalidOperationException("A NF-e foi emitida sem geração de DANFE (tpImp = 0). Para gerar mesmo assim, defina o formato em DanfeViewModel.Formato antes de criar o Danfe.");

                case FormatoDanfe.Normal:
                    // Na contingência off-line (tpEmis = 9) o documento auxiliar é o DANFE Simplificado Tipo 2 com QR Code
                    // offline; o DANFE normal só pode representar a nota depois de autorizada.
                    if (ViewModel.IsContingenciaOfflinePendente)
                        throw new InvalidOperationException("A NF-e foi emitida em contingência off-line (tpEmis = 9) e ainda não possui protocolo de autorização. Nessa situação só é possível gerar o DANFE Simplificado Tipo 2.");
                    break;

                case FormatoDanfe.SimplificadoEtiqueta:
                    break;

                case FormatoDanfe.SimplificadoTipo2:
                case FormatoDanfe.Nfce:
                    var nome = ViewModel.Formato == FormatoDanfe.Nfce ? "DANFE NFC-e" : "DANFE Simplificado Tipo 2";

                    if (string.IsNullOrWhiteSpace(ViewModel.QrCode))
                        throw new InvalidOperationException($"O {nome} exige o QR Code, que deve constar do XML da nota (infNFeSupl/qrCode).");

                    if (OpcoesSimplificado.LarguraPapel.HasValue && OpcoesSimplificado.LarguraPapel.Value < DanfeOpcoesSimplificado.LarguraMinimaTipo2)
                        throw new ArgumentOutOfRangeException(nameof(DanfeOpcoesSimplificado.LarguraPapel), $"O {nome} exige papel com largura mínima de {DanfeOpcoesSimplificado.LarguraMinimaTipo2} mm.");
                    break;

                default:
                    throw new NotSupportedException($"O formato {ViewModel.Formato} não é suportado.");
            }

            if (IsSimplificado) OpcoesSimplificado.Validar();
        }

        private void AdicionarMetadata()
        {
            var info = PdfDocument.Information;
            info[new org.pdfclown.objects.PdfName("ChaveAcesso")] = ViewModel.ChaveAcesso;
            info[new org.pdfclown.objects.PdfName("TipoDocumento")] = "DANFE";
            info.CreationDate = DateTime.Now;
            info.Creator = string.Format("{0} {1} - {2}", "DanfeSharp", System.Reflection.Assembly.GetExecutingAssembly().GetName().Version, "https://github.com/SilverCard/DanfeSharp");
            switch (ViewModel.Formato)
            {
                case FormatoDanfe.SimplificadoEtiqueta:
                    info[new org.pdfclown.objects.PdfName("TipoDocumento")] = "DANFE Simplificado - Etiqueta";
                    info.Title = "DANFE Simplificado - Etiqueta (Documento auxiliar da NFe)";
                    break;
                case FormatoDanfe.SimplificadoTipo2:
                    info[new org.pdfclown.objects.PdfName("TipoDocumento")] = "DANFE Simplificado Tipo 2";
                    info.Title = "DANFE Simplificado Tipo 2 (Documento auxiliar da NFe)";
                    break;
                case FormatoDanfe.Nfce:
                    info[new org.pdfclown.objects.PdfName("TipoDocumento")] = "DANFE NFC-e";
                    info.Title = "DANFE NFC-e (Documento auxiliar da NFC-e)";
                    break;
                default:
                    info.Title = "DANFE (Documento auxiliar da NFe)";
                    break;
            }
        }

        private Estilo CriarEstilo(float tFonteCampoCabecalho = 6, float tFonteCampoConteudo = 10)
        {
            return new Estilo(_FonteRegular, _FonteNegrito, _FonteItalico, tFonteCampoCabecalho, tFonteCampoConteudo);
        }

        public void Gerar()
        {
            if (_FoiGerado) throw new InvalidOperationException("O Danfe já foi gerado.");

            if (IsSimplificado)
            {
                GerarSimplificado();
                _FoiGerado = true;
                return;
            }

            IdentificacaoEmitente.Logo = _LogoObject;
            var tabela = new TabelaProdutosServicos(ViewModel, EstiloPadrao);      
                    
            while (true)
            {
                DanfePagina p = CriarPagina();                   
               
                tabela.SetPosition(p.RetanguloCorpo.Location);
                tabela.SetSize(p.RetanguloCorpo.Size);
                tabela.Draw(p.Gfx);

                p.Gfx.Stroke();
                p.Gfx.Flush();

                if (tabela.CompletamenteDesenhada) break;            

            }

            PreencherNumeroFolhas();
            _FoiGerado = true;

        }

        private void GerarSimplificado()
        {
            var o = OpcoesSimplificado;

            // Padrões: Tipo 2 e NFC-e em bobina de 80 mm; Etiqueta com 100 mm, largura comum no comércio eletrônico. Sem altura
            // definida, a página tem a altura do conteúdo.
            float largura = o.LarguraPapel ?? (IsCupom ? 80F : 100F);
            float? altura = o.AlturaPapel;
            float larguraConteudo = largura - 2 * o.MargemLateral;

            if (IsCupom)
            {
                var construtor = new ConstrutorCupom(ViewModel, o, EstiloPadrao, _LogoObject, larguraConteudo);

                // Contingência off-line sem autorização: segunda via, que fica no estabelecimento (NT 2026.003, item 3.1.9).
                if (ViewModel.IsContingenciaOfflinePendente)
                {
                    PaginadorSimplificado.Gerar(PdfDocument, construtor.Montar(ConstrutorCupom.TextoViaConsumidor), largura, altura, o.MargemLateral, o.MargemVertical);
                    PaginadorSimplificado.Gerar(PdfDocument, construtor.Montar(ConstrutorCupom.TextoViaEstabelecimento), largura, altura, o.MargemLateral, o.MargemVertical);
                }
                else
                {
                    PaginadorSimplificado.Gerar(PdfDocument, construtor.Montar(null), largura, altura, o.MargemLateral, o.MargemVertical);
                }
            }
            else
            {
                var construtor = new ConstrutorEtiqueta(ViewModel, o, EstiloPadrao, larguraConteudo);
                PaginadorSimplificado.Gerar(PdfDocument, construtor.Montar(), largura, altura, o.MargemLateral, o.MargemVertical);
            }
        }

        private DanfePagina CriarPagina()
        {
            DanfePagina p = new DanfePagina(this);
            Paginas.Add(p);
            p.DesenharBlocos(Paginas.Count == 1);
            p.DesenharCreditos();

            // Ambiente de homologação
            // 7. O DANFE emitido para representar NF-e cujo uso foi autorizado em ambiente de
            // homologação sempre deverá conter a frase “SEM VALOR FISCAL” no quadro “Informações
            // Complementares” ou em marca d’água destacada.
            if (ViewModel.TipoAmbiente == 2)
                p.DesenharAvisoHomologacao();

            return p;
        }

        internal T CriarBloco<T>() where T : BlocoBase
        {
            return (T)Activator.CreateInstance(typeof(T), ViewModel, EstiloPadrao);
        }

        internal T CriarBloco<T>(Estilo estilo) where T : BlocoBase
        {
            return (T)Activator.CreateInstance(typeof(T), ViewModel, estilo);
        }

        internal T AdicionarBloco<T>() where T: BlocoBase
        {
            var bloco = CriarBloco<T>();
            _Blocos.Add(bloco);
            return bloco;
        }

        internal T AdicionarBloco<T>(Estilo estilo) where T : BlocoBase
        {
            var bloco = CriarBloco<T>(estilo);
            _Blocos.Add(bloco);
            return bloco;
        }

        internal void AdicionarBloco(BlocoBase bloco)
        {
            _Blocos.Add(bloco);
        }

        internal void PreencherNumeroFolhas()
        {
            int nFolhas = Paginas.Count;
            for (int i = 0; i < Paginas.Count; i++)
            {
                Paginas[i].DesenhaNumeroPaginas(i + 1, nFolhas);               
            }
        }

        public void Salvar(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));

            File.Save(path, SerializationModeEnum.Incremental);
        }

        public void Salvar(System.IO.Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            File.Save(new org.pdfclown.bytes.Stream(stream), SerializationModeEnum.Incremental);            
        }

        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    File.Dispose();
                }

                // TODO: free unmanaged resources (unmanaged objects) and override a finalizer below.
                // TODO: set large fields to null.

                disposedValue = true;
            }
        }

        // TODO: override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        // ~Danfe() {
        //   // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
        //   Dispose(false);
        // }

        // This code added to correctly implement the disposable pattern.
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            Dispose(true);
            // TODO: uncomment the following line if the finalizer is overridden above.
            // GC.SuppressFinalize(this);
        }
        #endregion
    }
}
