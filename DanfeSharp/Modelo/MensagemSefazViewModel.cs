namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Mensagem da SEFAZ para o emissor retornada no protocolo de autorização (grupo PR13: cMsg e xMsg), como os
    /// alertas da autorização com alerta da NT 2026.002.
    /// </summary>
    public class MensagemSefazViewModel
    {
        /// <summary>
        /// <para>Código da mensagem</para>
        /// <para>Tag cMsg</para>
        /// </summary>
        public string Codigo { get; set; }

        /// <summary>
        /// <para>Texto da mensagem</para>
        /// <para>Tag xMsg</para>
        /// </summary>
        public string Mensagem { get; set; }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Codigo) ? Mensagem : $"{Codigo} - {Mensagem}";
        }
    }
}
