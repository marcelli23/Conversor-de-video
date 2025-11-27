using Grpc.Net.Client;
using Servidor; 
using Google.Protobuf;
using Grpc.Core; 

var canal = GrpcChannel.ForAddress("https://localhost:7219"); 
var cliente = new ConversorVideo.ConversorVideoClient(canal);

Console.WriteLine("=== SISTEMA DE CONVERSÃO VÍDEO -> GIF ===");
Console.Write("Arraste o vídeo aqui ou digite o caminho: ");

var caminhoVideo = Console.ReadLine()?.Replace("\"", "").Trim();

if (string.IsNullOrEmpty(caminhoVideo) || !File.Exists(caminhoVideo))
{
    Console.WriteLine("Erro: Arquivo não encontrado!");
    return;
}

var caminhoGif = Path.ChangeExtension(caminhoVideo, ".gif");

Console.WriteLine($"\nConectando ao servidor em {canal.Target}...");

try 
{
    using var chamada = cliente.ConverterParaGif();

    var envioTask = Task.Run(async () =>
    {
        Console.WriteLine(">> Iniciando envio do arquivo...");
        
        byte[] buffer = new byte[32 * 1024];
        using var fs = File.OpenRead(caminhoVideo);
        int bytesLidos;
        bool primeiroPedaco = true;

        while ((bytesLidos = await fs.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            await chamada.RequestStream.WriteAsync(new ArquivoChunk
            {
                Conteudo = ByteString.CopyFrom(buffer, 0, bytesLidos),
                NomeArquivo = primeiroPedaco ? Path.GetFileName(caminhoVideo) : ""
            });
            primeiroPedaco = false;
            Console.Write(">");
        }

        await chamada.RequestStream.CompleteAsync();
        Console.WriteLine("\n>> Envio concluído! Aguardando conversão...");
    });

    var recebimentoTask = Task.Run(async () =>
    {
        using var fs = File.Create(caminhoGif);
        await foreach (var resposta in chamada.ResponseStream.ReadAllAsync())
        {
            await fs.WriteAsync(resposta.Conteudo.Memory);
            Console.Write("<"); 
        }
    });

    await Task.WhenAll(envioTask, recebimentoTask);

    Console.WriteLine($"\n\n[SUCESSO] Conversão finalizada!");
    Console.WriteLine($"GIF salvo em: {caminhoGif}");
}
catch (Exception ex)
{
    Console.WriteLine($"\n[ERRO] Aconteceu um problema: {ex.Message}");
}

Console.WriteLine("\nPressione qualquer tecla para sair...");
Console.ReadKey();