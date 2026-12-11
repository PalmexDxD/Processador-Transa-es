using System.Globalization;

namespace ProcessadorTransacoes;

/// <summary>
/// Guarda os dados de cada transação lida do ficheiro CSV.
/// </summary>
public class Transacao
{
    public string Id { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
    public string ClienteId { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public string Severidade { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}

public static class Program
{
    private static readonly CultureInfo Euro = new("pt-PT");

    public static void Main(string[] args)
    {
        string caminhoFicheiro = ResolverCaminhoFicheiro();

        if (!File.Exists(caminhoFicheiro))
        {
            Console.WriteLine("Erro: O ficheiro de transações não foi encontrado.");
            Console.WriteLine("Pressione qualquer tecla para sair...");
            AguardarTecla();
            return;
        }

        List<Transacao> transacoes = new();
        int descartadas = 0;

        try
        {
            foreach (string linha in File.ReadAllLines(caminhoFicheiro))
            {
                if (string.IsNullOrWhiteSpace(linha))
                    continue;

                if (TryParseLinha(linha, out Transacao? transacao))
                    transacoes.Add(transacao!);
                else
                    descartadas++;
            }
        }
        catch (IOException)
        {
            Console.WriteLine("Erro: O ficheiro de transações não foi encontrado.");
            Console.WriteLine("Pressione qualquer tecla para sair...");
            AguardarTecla();
            return;
        }

        // Estatísticas
        int info = transacoes.Count(t => t.Severidade == "INFO");
        int error = transacoes.Count(t => t.Severidade == "ERROR");
        int critical = transacoes.Count(t => t.Severidade == "CRITICAL");
        decimal valorEmRisco = transacoes
            .Where(t => t.Severidade is "ERROR" or "CRITICAL")
            .Sum(t => t.Valor);

        // Relatório
        Console.WriteLine("=== RELATÓRIO DIÁRIO DE TRANSAÇÕES ===");
        Console.WriteLine($"Total de linhas válidas: {transacoes.Count}");
        Console.WriteLine($"Transações descartadas/inválidas: {descartadas}");
        Console.WriteLine("Distribuição por Severidade:");
        Console.WriteLine($"- INFO: {info}");
        Console.WriteLine($"- ERROR: {error}");
        Console.WriteLine($"- CRITICAL: {critical}");
        Console.WriteLine($"Total financeiro em risco (ERROR + CRITICAL): {valorEmRisco.ToString("0.00", Euro)} €");
        Console.WriteLine("Transações Críticas Detectadas (IP Mascarado):");

        foreach (Transacao t in transacoes.Where(t => t.Severidade == "CRITICAL"))
        {
            Console.WriteLine($"- [{t.Id}] Cliente: {t.ClienteId} | IP: {MascararIp(t.Ip)} | Valor: {t.Valor.ToString("0.00", Euro)} €");
        }

        Console.WriteLine("======================================");
        Console.WriteLine("Pressione qualquer tecla para sair...");
        AguardarTecla();
    }

    /// <summary>
    /// Procura o ficheiro transacoes.csv na pasta do projeto (e, por comodidade,
    /// também na pasta de trabalho atual).
    /// </summary>
    private static string ResolverCaminhoFicheiro()
    {
        string[] candidatos =
        {
            Path.Combine(Directory.GetCurrentDirectory(), "transacoes.csv"),
            Path.Combine(AppContext.BaseDirectory, "transacoes.csv")
        };

        foreach (string candidato in candidatos)
        {
            if (File.Exists(candidato))
                return candidato;
        }

        return candidatos[0];
    }

    /// <summary>
    /// Tenta parsear uma linha CSV no formato:
    /// IdTransacao,Data,ClienteId,IP,Severidade,Valor
    /// Retorna true se a linha for válida.
    /// </summary>
    private static bool TryParseLinha(string linha, out Transacao? transacao)
    {
        transacao = null;

        string[] campos = linha.Split(',');
        if (campos.Length != 6)
            return false;

        string id = campos[0].Trim();
        string data = campos[1].Trim();
        string clienteId = campos[2].Trim();
        string ip = campos[3].Trim();
        string severidade = campos[4].Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(id) ||
            string.IsNullOrWhiteSpace(data) ||
            string.IsNullOrWhiteSpace(clienteId) ||
            string.IsNullOrWhiteSpace(ip))
            return false;

        if (severidade is not ("INFO" or "ERROR" or "CRITICAL"))
            return false;

        if (!decimal.TryParse(campos[5].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valor) ||
            valor < 0)
            return false;

        transacao = new Transacao
        {
            Id = id,
            Data = data,
            ClienteId = clienteId,
            Ip = ip,
            Severidade = severidade,
            Valor = valor
        };

        return true;
    }

    /// <summary>
    /// Espera por uma tecla quando existe um console interativo;
    /// evita exceções quando a entrada está redirecionada (ex.: CI/CD).
    /// </summary>
    private static void AguardarTecla()
    {
        if (!Console.IsInputRedirected)
            Console.ReadKey();
    }

    /// <summary>
    /// Mascarar o último segmento de um IP para respeitar o RGPD.
    /// Ex.: 192.168.1.50 -> 192.168.1.xxx
    /// </summary>
    private static string MascararIp(string ip)
    {
        string[] partes = ip.Split('.');
        if (partes.Length < 2)
            return ip;

        partes[^1] = "xxx";
        return string.Join(".", partes);
    }
}
