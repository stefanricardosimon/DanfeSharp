namespace DanfeSharp
{
    /// <summary>
    /// Posição do QR Code no DANFE Simplificado Tipo 2 (NT 2026.003, item 3.1.6) e no DANFE NFC-e.
    /// </summary>
    public enum PosicaoQrCode
    {
        /// <summary>
        /// À esquerda das informações do consumidor e da identificação da NF-e quando houver largura suficiente;
        /// centralizado nos papéis mais estreitos.
        /// </summary>
        Automatica,

        /// <summary>
        /// À esquerda das informações do consumidor e da identificação da NF-e (figura 5 da NT).
        /// </summary>
        Lateral,

        /// <summary>
        /// Centralizado, abaixo das informações do consumidor e da identificação da NF-e (figura 6 da NT).
        /// </summary>
        Centralizado
    }
}
