namespace Fili.PlaySphere.Translations.Languages;

public partial class Portuguese
{
    public string Stores_AmazonDescription => "Ofertas do Prime Gaming e exclusivos da Amazon, através da CLI nile.";
    public string Stores_BackendProbeFailed => "A deteção do backend falhou: {0}";
    public string Stores_Counts_Many => "{0} jogos · {1} instalados";
    public string Stores_Counts_One => "{0} jogo · {1} instalados";
    public string Stores_EpicDescription => "Jogos grátis semanais e o ecossistema Unreal, através da CLI legendary.";
    public string Stores_EpicOfflineImportHint => "Indique uma pasta com as suas instalações de jogos da Epic (por exemplo, a pasta onde a Epic instala, ou um jogo copiado ou com cópia de segurança). Cada subpasta passa a ser um jogo e o executável é detetado automaticamente — instaladores, desinstaladores e componentes redistribuíveis são ignorados. Estes jogos iniciam diretamente a partir do disco: sem iniciar sessão, sem a CLI legendary, sem internet.";
    public string Stores_GogDescription => "Instaladores sem DRM e clássicos corrigidos com carinho, através do gogdl.";
    public string Stores_GogOfflineImportHint => "Indique uma pasta de instalações da GOG (por exemplo, “GOG Games”, ou o resultado de um instalador offline). Cada jogo é lido a partir do manifesto goggame-*.info, quando existe — o que dá o título real e a tarefa de jogo —, caso contrário o executável é detetado automaticamente. Por não terem DRM, funcionam diretamente a partir do disco, sem iniciar sessão e sem internet.";
    public string Stores_HowLinkingWorksBody => "Cada loja funciona com o seu próprio backend — steam-client para a Steam, legendary para a Epic, gogdl para a GOG e nile para a Amazon. Os jogos que já estão neste computador (instalações locais e pastas que adicionar) são importados automaticamente e continuam jogáveis sem iniciar sessão, sem ligação à loja e sem internet. Iniciar sessão na GOG ou na Epic é opcional: apenas acrescenta o resto da biblioteca da sua conta. As lojas sem backend recorrem a “Ligar (demo)”, que apenas carrega dados de exemplo fictícios.";
    public string Stores_HowStoreLinkingWorks => "Como funciona a ligação às lojas";
    public string Stores_ImportedFrom => "Importado de {0}.";
    public string Stores_Intro => "Ligue as suas contas das lojas e traga a biblioteca de cada launcher para a esfera. A autenticação e a sincronização são simuladas neste protótipo.";
    public string Stores_Linked => "Ligada";
    public string Stores_LocalAccount => "Conta local";
    public string Stores_LocalInstalls => "Instalações locais";
    public string Stores_NoBackendImplemented => "Ainda não há backend implementado.";
    public string Stores_NoGamesYet => "Ainda não há jogos";
    public string Stores_NoRealBackendAttached => "Este jogo não tem nenhum backend real associado.";
    public string Stores_SteamDescription => "O maior catálogo de PC, registo do tempo de jogo e gravações na nuvem.";
    public string Stores_StoreGames => "Jogos das lojas";
    public string Stores_UnknownDeveloper => "Desconhecido";
}
