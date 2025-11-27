using Grpc.Core;
using Servidor; 
using System.Diagnostics;

namespace Servidor.Services
{
    public class ConversorService : ConversorVideo.ConversorVideoBase
    {
        private readonly ILogger<ConversorService> _logger;
        private readonly string _pastaTemp;

        public ConversorService(ILogger<ConversorService> logger)
        {
            _logger = logger;
           
            _pastaTemp = Path.Combine(Path.GetTempPath(), "TrabalhoGrpc");
            if (!Directory.Exists(_pastaTemp)) Directory.CreateDirectory(_pastaTemp);
        }

        public override async Task ConverterParaGif(IAsyncStreamReader<ArquivoChunk> requestStream, IServerStreamWriter<ArquivoChunk> responseStream, ServerCallContext context)
        {
            string caminhoEntrada = "";
            string caminhoSaida = "";

            try
            {
               
                FileStream? fs = null;
                
              
                await foreach (var chunk in requestStream.ReadAllAsync())
                {
                    if (fs == null)
                    {
                        var nomeArquivo = chunk.NomeArquivo;
                        caminhoEntrada = Path.Combine(_pastaTemp, nomeArquivo);
                        caminhoSaida = Path.Combine(_pastaTemp, Path.GetFileNameWithoutExtension(nomeArquivo) + ".gif");

                       
                        if (File.Exists(caminhoEntrada)) File.Delete(caminhoEntrada);
                        
                        fs = File.Create(caminhoEntrada);
                        _logger.LogInformation($"Recebendo arquivo: {nomeArquivo}");
                    }
                    
                   
                    await fs.WriteAsync(chunk.Conteudo.Memory);
                }
                
                if (fs != null) await fs.DisposeAsync();

               
                _logger.LogInformation("Iniciando conversão...");
                RodarFFmpeg(caminhoEntrada, caminhoSaida);

              
                _logger.LogInformation("Enviando GIF de volta...");
                
               
                byte[] buffer = new byte[32 * 1024];
                using var fsLeitura = File.OpenRead(caminhoSaida);
                int bytesLidos;

                while ((bytesLidos = await fsLeitura.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await responseStream.WriteAsync(new ArquivoChunk 
                    { 
                        Conteudo = Google.Protobuf.ByteString.CopyFrom(buffer, 0, bytesLidos) 
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro no processo: {ex.Message}");
               
            }
        }

 private void RodarFFmpeg(string entrada, string saida)
        {
      
            var caminhoExecutavel = @"C:\ffmpeg\bin\ffmpeg.exe"; 
            
            if (!File.Exists(caminhoExecutavel))
            {
               
                throw new FileNotFoundException($"Não achei o ffmpeg em: {caminhoExecutavel}");
            }

            
            var processo = new Process();
            processo.StartInfo.FileName = caminhoExecutavel;
            processo.StartInfo.Arguments = $"-i \"{entrada}\" -vf \"fps=10,scale=320:-1\" -y \"{saida}\"";
            processo.StartInfo.UseShellExecute = false;
            processo.StartInfo.CreateNoWindow = true;
            
            processo.Start();
            processo.WaitForExit(); 
        }
    }
}