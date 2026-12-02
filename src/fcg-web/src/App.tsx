import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from "react";
import {
  ArrowRight, ArrowUpRight, BadgePercent, BookOpen, Check, ChevronDown,
  CircleHelp, Compass, Gamepad2, Gauge, LogOut, Menu, Plus, Search,
  Shield, Sparkles, Trophy, Users, X,
} from "lucide-react";
import { api, type AuthResult, type Game, type OwnedGame, type Promotion, type User } from "./api";

type Page = "dashboard" | "catalog" | "library" | "promotions" | "users";
type Notice = { kind: "success" | "error"; message: string };
const navItems: { id: Page; label: string; icon: typeof Gauge }[] = [
  { id: "dashboard", label: "Visão geral", icon: Gauge },
  { id: "catalog", label: "Explorar jogos", icon: Compass },
  { id: "library", label: "Minha biblioteca", icon: BookOpen },
  { id: "promotions", label: "Ofertas", icon: BadgePercent },
];
const pictures: Record<string, string> = {
  "The Last of Us Part I": "photo-1542751371-adc38448a05e",
  "God of War Ragnarök": "photo-1511512578047-dfb367046420",
  "Horizon Forbidden West": "photo-1542751371-adc38448a05e",
  "Cyberpunk 2077": "photo-1605899435973-ca2d1a8861cf",
  "Elden Ring": "photo-1518709268805-4e9042af9f23",
  "Ghost of Tsushima": "photo-1535223289827-42f1e9919769",
  default: "photo-1511512578047-dfb367046420",
};
const picture = (title: string, width = 900) =>
  `https://images.unsplash.com/${pictures[title] ?? pictures.default}?auto=format&fit=crop&w=${width}&q=85`;
const money = (value: number) => value === 0 ? "Grátis" : `R$ ${value.toFixed(2).replace(".", ",")}`;

function App() {
  const [session, setSession] = useState<AuthResult | null>(() => {
    try {
      const saved = localStorage.getItem("fcg-session");
      if (!saved) return null;
      const parsed = JSON.parse(saved) as AuthResult;
      return new Date(parsed.expiresAt).getTime() > Date.now() ? parsed : null;
    } catch {
      localStorage.removeItem("fcg-session");
      return null;
    }
  });
  const [page, setPage] = useState<Page>("dashboard");
  const [games, setGames] = useState<Game[]>([]);
  const [library, setLibrary] = useState<OwnedGame[]>([]);
  const [promotions, setPromotions] = useState<Promotion[]>([]);
  const [users, setUsers] = useState<User[]>([]);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [authOpen, setAuthOpen] = useState(!session);
  const [showRegister, setShowRegister] = useState(false);
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState("Todos os jogos");
  const [mobileMenu, setMobileMenu] = useState(false);
  const [dialog, setDialog] = useState<"game" | "promotion" | null>(null);

  const isAdmin = session?.user.role === "Admin";
  const announce = useCallback((kind: Notice["kind"], message: string) => {
    setNotice({ kind, message });
    window.setTimeout(() => setNotice(null), 4200);
  }, []);

  const refresh = useCallback(async () => {
    try {
      const [nextGames, nextPromotions] = await Promise.all([
        api<Game[]>("/api/games/"),
        api<Promotion[]>("/api/promotions/"),
      ]);
      setGames(nextGames);
      setPromotions(nextPromotions);
      if (session) {
        const [nextLibrary, nextUsers] = await Promise.all([
          api<OwnedGame[]>("/api/library/", {}, session.token),
          session.user.role === "Admin" ? api<User[]>("/api/users/", {}, session.token) : Promise.resolve([]),
        ]);
        setLibrary(nextLibrary);
        setUsers(nextUsers);
      } else {
        setLibrary([]);
        setUsers([]);
      }
    } catch (error) {
      announce("error", error instanceof Error ? error.message : "Não foi possível carregar a plataforma.");
    }
  }, [announce, session]);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  useEffect(() => {
    if (session) localStorage.setItem("fcg-session", JSON.stringify(session));
    else localStorage.removeItem("fcg-session");
  }, [session]);

  const ownedIds = useMemo(() => new Set(library.map((game) => game.id)), [library]);
  const filteredGames = useMemo(() => games.filter((game) => {
    const matchesSearch = `${game.title} ${game.description}`.toLowerCase().includes(search.toLowerCase());
    const matchesFilter = filter === "Minha lista" ? ownedIds.has(game.id)
      : filter === "Com desconto" ? game.discountPercent != null
      : filter === "Preço baixo" ? game.price < 200
      : true;
    return matchesSearch && matchesFilter;
  }), [filter, games, ownedIds, search]);

  async function submitAuth(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = Object.fromEntries(new FormData(form).entries());
    try {
      if (showRegister) {
        await api<User>("/api/auth/register", {
          method: "POST",
          body: JSON.stringify({ name: data.name, email: data.email, password: data.password }),
        });
        announce("success", "Conta criada! Entre com seu e-mail e senha.");
        setShowRegister(false);
        form.reset();
        return;
      }
      const result = await api<AuthResult>("/api/auth/login", {
        method: "POST",
        body: JSON.stringify({ email: data.email, password: data.password }),
      });
      setSession(result);
      setAuthOpen(false);
      announce("success", `Boas-vindas, ${result.user.name.split(" ")[0]}!`);
    } catch (error) {
      announce("error", error instanceof Error ? error.message : "Falha na autenticação.");
    }
  }

  async function acquire(game: Game) {
    if (!session) {
      setShowRegister(false);
      setAuthOpen(true);
      announce("error", "Entre na sua conta para adicionar jogos à biblioteca.");
      return;
    }
    try {
      await api(`/api/library/${game.id}/acquire`, { method: "POST" }, session.token);
      await refresh();
      announce("success", `${game.title} agora faz parte da sua biblioteca.`);
    } catch (error) {
      announce("error", error instanceof Error ? error.message : "Não foi possível adquirir o jogo.");
    }
  }

  async function submitGame(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!session) return;
    const data = Object.fromEntries(new FormData(event.currentTarget).entries());
    try {
      await api("/api/games/", {
        method: "POST",
        body: JSON.stringify({ title: data.title, description: data.description, price: Number(data.price) }),
      }, session.token);
      setDialog(null);
      await refresh();
      announce("success", "Jogo adicionado ao catálogo.");
    } catch (error) {
      announce("error", error instanceof Error ? error.message : "Não foi possível cadastrar o jogo.");
    }
  }

  async function submitPromotion(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!session) return;
    const data = Object.fromEntries(new FormData(event.currentTarget).entries());
    const gameId = String(data.gameId ?? "");
    try {
      await api("/api/promotions/", {
        method: "POST",
        body: JSON.stringify({
          name: data.name,
          description: data.description,
          discountPercent: Number(data.discountPercent),
          startsAt: new Date(String(data.startsAt)).toISOString(),
          endsAt: new Date(String(data.endsAt)).toISOString(),
          gameId: gameId || null,
        }),
      }, session.token);
      setDialog(null);
      await refresh();
      announce("success", "Promoção criada e publicada.");
    } catch (error) {
      announce("error", error instanceof Error ? error.message : "Não foi possível criar a promoção.");
    }
  }

  async function updateUser(user: User, changes: { role?: User["role"]; isActive?: boolean }) {
    if (!session) return;
    const [path, body] = changes.role
      ? [`/api/users/${user.id}/role`, { role: changes.role }]
      : [`/api/users/${user.id}/status`, { isActive: changes.isActive }];
    try {
      await api(path, { method: "PATCH", body: JSON.stringify(body) }, session.token);
      await refresh();
      announce("success", "Permissões da conta atualizadas.");
    } catch (error) {
      announce("error", error instanceof Error ? error.message : "Não foi possível atualizar a conta.");
    }
  }

  function signOut() {
    setSession(null);
    setPage("dashboard");
    setAuthOpen(true);
    setShowRegister(false);
    announce("success", "Você saiu da sua conta.");
  }

  const navigation = isAdmin
    ? [...navItems, { id: "users" as Page, label: "Usuários", icon: Users }]
    : navItems;
  const ownedGames = library.map((game) => ({ ...game, discountPercent: null }));
  const firstName = session?.user.name.split(" ")[0] ?? "Jogador";

  return (
    <div className="app-shell">
      <aside className={`sidebar ${mobileMenu ? "sidebar-open" : ""}`}>
        <a className="brand" href="#" onClick={(event) => { event.preventDefault(); setPage("dashboard"); }}>
          <span className="brand-mark"><Gamepad2 size={21} strokeWidth={2.2} /></span>
          <span className="brand-name">fcg<span>games</span></span>
          <span className="brand-live" />
        </a>
        <div className="side-label">MENU PRINCIPAL</div>
        <nav className="main-nav" aria-label="Navegação principal">
          {navigation.map(({ id, label, icon: Icon }) => (
            <button key={id} className={`nav-link ${page === id ? "nav-link-active" : ""}`}
              onClick={() => { setPage(id); setMobileMenu(false); }}>
              <Icon size={18} strokeWidth={1.8} /><span>{label}</span>
              {id === "promotions" && promotions.length > 0 && <span className="nav-count">{promotions.length}</span>}
              {id === "library" && library.length > 0 && <span className="nav-count">{library.length}</span>}
            </button>
          ))}
        </nav>
        <div className="sidebar-bottom">
          <div className="side-label">SUA JORNADA</div>
          <div className="journey-card">
            <span className="journey-icon"><Trophy size={17} /></span>
            <div className="journey-copy"><strong>Pronto para jogar?</strong><span>Encontre sua próxima aventura.</span></div>
            <button className="journey-arrow" aria-label="Explorar jogos" onClick={() => setPage("catalog")}><ArrowRight size={16} /></button>
          </div>
          <button className="help-link"><CircleHelp size={17} /> Central de ajuda</button>
          <div className="side-foot"><span className="foot-dot" /> Todos os sistemas operacionais <span>v1.0</span></div>
        </div>
      </aside>

      <main className="main-content">
        <header className="topbar">
          <div className="breadcrumb"><button className="mobile-menu" onClick={() => setMobileMenu(!mobileMenu)} aria-label="Abrir menu"><Menu size={19} /></button><span>Plataforma</span><span className="breadcrumb-slash">/</span><strong>{pageTitle(page)}</strong></div>
          <div className="topbar-right">
            <span className="topbar-date"><span className="foot-dot" /> SERVIDORES ONLINE</span>
            <span className="topbar-divider" />
            {session ? (
              <div className="user-chip">
                <div className="avatar">{initials(session.user.name)}</div>
                <div className="user-chip-copy"><strong>{session.user.name}</strong><span>{isAdmin ? "Administrador" : "Jogador"}</span></div>
                <button className="icon-btn logout-btn" onClick={signOut} aria-label="Sair"><LogOut size={17} /></button>
              </div>
            ) : <button className="login-top" onClick={() => setAuthOpen(true)}>Entrar <ArrowRight size={15} /></button>}
          </div>
        </header>

        <div className="page-body">
          {notice && <div className={`toast toast-${notice.kind}`} role="status"><span>{notice.kind === "success" ? <Check size={17} /> : <X size={17} />}</span>{notice.message}<button aria-label="Fechar" onClick={() => setNotice(null)}><X size={15} /></button></div>}
          {page === "dashboard" && <Dashboard
            firstName={firstName} games={games} library={library} promotions={promotions} isAdmin={isAdmin}
            ownedIds={ownedIds} onNavigate={setPage} onAcquire={acquire} onCreateGame={() => setDialog("game")} />}
          {page === "catalog" && <Catalog games={filteredGames} ownedIds={ownedIds} query={search} filter={filter}
            onQuery={setSearch} onFilter={setFilter} onAcquire={acquire} isAdmin={isAdmin}
            onCreateGame={() => setDialog("game")} />}
          {page === "library" && <Library games={ownedGames} onNavigate={setPage} />}
          {page === "promotions" && <Promotions promotions={promotions} isAdmin={isAdmin}
            onCreate={() => setDialog("promotion")} onNavigate={setPage} />}
          {page === "users" && isAdmin && <UserManagement users={users} onUpdate={updateUser} />}
        </div>
        <footer className="page-footer"><span>© 2025 FCG — FIAP CLOUD GAMES</span><span>FEITO PARA QUEM AMA JOGAR <span className="footer-spark">✳</span></span></footer>
      </main>

      {authOpen && <Modal onClose={() => setAuthOpen(false)} wide={false}>
        <div className="auth-visual">        <span className="auth-kicker"><span className="foot-dot" /> PLAYER AREA</span><span className="auth-art-icon"><Gamepad2 size={40} /></span><p>Seu próximo jogo favorito começa <span>aqui.</span></p><span className="auth-caption">UM UNIVERSO DE JOGOS. UMA SÓ CONTA.</span></div>
        <div className="auth-panel">
          <button className="modal-close" onClick={() => setAuthOpen(false)} aria-label="Fechar"><X size={18} /></button>
          <span className="section-eyebrow">{showRegister ? "FAÇA PARTE DA COMUNIDADE" : "BEM-VINDO DE VOLTA"}</span>
          <h2>{showRegister ? "Criar conta" : "Acesse sua conta"}</h2>
          <p className="auth-subtitle">{showRegister ? "Seu universo gamer em um só lugar." : "Sua próxima aventura está esperando."}</p>
          <form onSubmit={submitAuth} className="form-stack">
            {showRegister && <label>Seu nome<input name="name" autoComplete="name" minLength={2} placeholder="Como podemos te chamar?" required /></label>}
            <label>E-mail<input name="email" type="email" autoComplete="email" placeholder="voce@email.com" required /></label>
            <label>Senha<input name="password" type="password" autoComplete={showRegister ? "new-password" : "current-password"} minLength={showRegister ? 8 : undefined} placeholder={showRegister ? "8+ caracteres, número e símbolo" : "Sua senha"} required /></label>
            <button className="btn-primary auth-submit" type="submit">{showRegister ? "Criar minha conta" : "Entrar na plataforma"}<ArrowRight size={16} /></button>
          </form>
          <p className="auth-toggle">{showRegister ? "Já tem uma conta?" : "Ainda não tem uma conta?"} <button onClick={() => setShowRegister(!showRegister)}>{showRegister ? "Fazer login" : "Criar conta"}</button></p>
          <p className="auth-terms">Ao continuar, você concorda com nossos <span>Termos de Uso</span> e <span>Política de Privacidade.</span></p>
        </div>
      </Modal>}

      {dialog && <Modal onClose={() => setDialog(null)}>
        {dialog === "game" ? <FormDialog title="Adicionar novo jogo" eyebrow="CATÁLOGO" onSubmit={submitGame} onCancel={() => setDialog(null)}>
          <label>Nome do jogo<input name="title" minLength={2} maxLength={120} placeholder="Ex.: Hollow Knight: Silksong" required /></label>
          <label>Descrição<textarea name="description" maxLength={2000} rows={3} placeholder="Uma breve descrição do jogo." required /></label>
          <label>Preço (R$)<input name="price" type="number" min="0" max="100000" step="0.01" placeholder="199.90" required /></label>
        </FormDialog> : <FormDialog title="Criar promoção" eyebrow="OFERTAS" onSubmit={submitPromotion} onCancel={() => setDialog(null)}>
          <label>Nome da promoção<input name="name" minLength={2} maxLength={120} placeholder="Ex.: Semana gamer" required /></label>
          <label>Descrição<input name="description" maxLength={500} placeholder="Válida por tempo limitado." required /></label>
          <label>Desconto (%)<input name="discountPercent" type="number" min="0.01" max="100" step="0.01" placeholder="25" required /></label>
          <label>Jogo<select name="gameId" defaultValue=""><option value="">Todos os jogos</option>{games.map((game) => <option key={game.id} value={game.id}>{game.title}</option>)}</select></label>
          <div className="form-row"><label>Início<input name="startsAt" type="datetime-local" required /></label><label>Término<input name="endsAt" type="datetime-local" required /></label></div>
        </FormDialog>}
      </Modal>}
    </div>
  );
}

function Dashboard({ firstName, games, library, promotions, isAdmin, ownedIds, onNavigate, onAcquire, onCreateGame }: {
  firstName: string; games: Game[]; library: OwnedGame[]; promotions: Promotion[]; isAdmin: boolean;
  ownedIds: Set<string>; onNavigate: (page: Page) => void; onAcquire: (game: Game) => void; onCreateGame: () => void;
}) {
  const featured = games.length ? games.slice(0, 3) : [];
  return <div className="dashboard-page">
    <section className="welcome-strip"><div><span className="section-eyebrow">SEU ESPAÇO. SEU UNIVERSO.</span><h1>Bom te ver, <span>{firstName}.</span></h1><p>O que vamos jogar hoje?</p></div><div className="welcome-actions">{isAdmin && <button className="btn-primary" onClick={onCreateGame}><Plus size={15} /> Adicionar jogo</button>}<div className="welcome-decoration"><Sparkles size={16} /><span>LEVEL UP<br /><strong>YOUR GAME</strong></span></div></div></section>
    <section className="hero-card">
      <img className="hero-image" src="https://images.unsplash.com/photo-1511512578047-dfb367046420?auto=format&fit=crop&w=1600&q=85" alt="" />
      <div className="hero-vignette" /><div className="hero-content">
        <span className="hero-tag"><span /> SUA PRÓXIMA AVENTURA</span>
        <p className="hero-kicker">UMA NOVA JORNADA TE ESPERA</p>
        <h2>{games[0]?.title ?? "Descubra um novo universo"}</h2>
        <p className="hero-description">{games[0]?.description ?? "Conheça o catálogo e encontre o jogo perfeito para você."}</p>
        <div className="hero-actions">
          <button className="btn-primary" onClick={() => games[0] && onAcquire(games[0])}>
            {games[0] && ownedIds.has(games[0].id) ? "Na sua biblioteca" : "Adicionar à biblioteca"} <ArrowRight size={16} />
          </button>
          <button className="btn-ghost" onClick={() => onNavigate("catalog")}>Explorar catálogo</button>
        </div>
      </div>
      <div className="hero-index"><span>FEATURED</span><strong>01</strong><span className="hero-index-line" /></div>
      <div className="hero-pagination"><i className="active" /><i /><i /></div>
    </section>

    <section className="stats-grid">
      <Stat icon={<BookOpen size={18} />} label="NA SUA BIBLIOTECA" value={`${library.length} ${library.length === 1 ? "jogo" : "jogos"}`} note="Suas aventuras adquiridas" accent="mint" />
      <Stat icon={<Compass size={18} />} label="NO CATÁLOGO" value={`${games.length} opções`} note="Descubra seu próximo jogo" accent="blue" />
      <Stat icon={<BadgePercent size={18} />} label="OFERTAS ATIVAS" value={`${promotions.length} ${promotions.length === 1 ? "promoção" : "promoções"}`} note="Aproveite antes que acabem" accent="orange" />
    </section>

    <section className="section-block">
      <SectionHeading eyebrow="ESCOLHAS DA COMUNIDADE" title="Explore o universo" linkLabel="Ver catálogo completo" onLink={() => onNavigate("catalog")} />
      {featured.length ? <div className="game-grid">{featured.map((game, index) => <GameCard key={game.id} game={game} index={index} owned={ownedIds.has(game.id)} onAcquire={onAcquire} />)}</div>
        : <div className="empty-panel"><Gamepad2 size={26} /><strong>Seu catálogo está pronto para ganhar vida.</strong><span>{isAdmin ? "Adicione o primeiro jogo e comece a montar a plataforma." : "Explore os jogos assim que forem publicados pelo administrador."}</span></div>}
    </section>

    <section className="bottom-grid">
      <div className="collection-card"><div className="collection-top"><span className="mini-icon"><Trophy size={16} /></span><span className="collection-label">LEVEL UP YOUR GAME</span></div><h3>Um universo inteiro.<br />Uma única biblioteca.</h3><p>Todos os seus jogos, aventuras e próximas conquistas em um só lugar.</p><button className="inline-link" onClick={() => onNavigate("library")}>Ver minha biblioteca <ArrowRight size={15} /></button>      <div className="collection-orbit orbit-one" /><div className="collection-orbit orbit-two" /><Gamepad2 className="collection-watermark" size={88} /></div>
      <div className="promo-mini"><div className="promo-mini-top"><span className="section-eyebrow">TEMPO LIMITADO</span><BadgePercent size={20} /></div><h3>Uma boa oferta muda tudo.</h3><p>Descubra os jogos com descontos ativos e encontre sua próxima aventura por menos.</p><div className="promo-mini-bottom"><span><span className="foot-dot" /> {promotions.length} ofertas disponíveis</span><button aria-label="Ver ofertas" onClick={() => onNavigate("promotions")}><ArrowUpRight size={17} /></button></div></div>
    </section>
  </div>;
}

function Stat({ icon, label, value, note, accent }: { icon: ReactNode; label: string; value: string; note: string; accent: string }) {
  return <div className={`stat-card stat-${accent}`}><span className="stat-icon">{icon}</span><div className="stat-info"><span className="stat-label">{label}</span><strong>{value}</strong><span className="stat-note">{note}</span></div><span className="stat-arrow"><ArrowUpRight size={16} /></span></div>;
}

function SectionHeading({ eyebrow, title, linkLabel, onLink }: { eyebrow: string; title: string; linkLabel: string; onLink: () => void }) {
  return <div className="section-heading"><div><span className="section-eyebrow">{eyebrow}</span><h2>{title}</h2></div><button className="text-link" onClick={onLink}>{linkLabel}<ArrowRight size={15} /></button></div>;
}

function GameCard({ game, index, owned, onAcquire }: { game: Game; index: number; owned: boolean; onAcquire: (game: Game) => void }) {
  const genres = ["AÇÃO • AVENTURA", "RPG • FANTASIA", "EXPLORAÇÃO • MUNDO ABERTO"];
  const discountedPrice = game.discountPercent == null
    ? game.price
    : game.price * (1 - game.discountPercent / 100);
  return <article className="game-card">
    <div className="game-cover"><img src={picture(game.title, 800)} alt="" loading="lazy" /><span className="game-number">0{index + 1}</span>{game.discountPercent != null && <span className="discount-tag">−{game.discountPercent}%</span>}    <button className="cover-arrow" onClick={() => onAcquire(game)} disabled={owned} aria-label={`Adicionar ${game.title}`}><ArrowUpRight size={16} /></button></div>
    <div className="game-info"><span className="game-genre">{genres[index % genres.length]}</span><h3>{game.title}</h3><p>{game.description}</p><div className="game-card-bottom"><span className="game-prices"><span className="game-price">{money(discountedPrice)}</span>{game.discountPercent != null && <span className="game-original-price">{money(game.price)}</span>}</span><button className={`add-game-btn ${owned ? "owned" : ""}`} onClick={() => !owned && onAcquire(game)}>{owned ? <><Check size={14} /> NA BIBLIOTECA</> : <><Plus size={14} /> ADICIONAR</>}</button></div></div>
  </article>;
}

function Catalog({ games, ownedIds, query, filter, onQuery, onFilter, onAcquire, isAdmin, onCreateGame }: {
  games: Game[]; ownedIds: Set<string>; query: string; filter: string;
  onQuery: (value: string) => void; onFilter: (value: string) => void; onAcquire: (game: Game) => void;
  isAdmin: boolean; onCreateGame: () => void;
}) {
  return <div className="content-page"><PageIntro eyebrow="ENCONTRE SEU PRÓXIMO FAVORITO" title={<>Um mundo de jogos.<br /><span>Qual é a sua próxima missão?</span></>} description="A próxima grande aventura pode começar com uma busca." action={isAdmin ? <button className="btn-primary" onClick={onCreateGame}><Plus size={16} /> Adicionar jogo</button> : undefined} />
    <div className="catalog-tools"><label className="search-field"><Search size={18} /><input value={query} onChange={(event) => onQuery(event.target.value)} placeholder="Buscar por jogos, aventuras..." aria-label="Buscar jogos" /></label><label className="select-wrap"><span>Ordenar:</span><select value={filter} onChange={(event) => onFilter(event.target.value)}><option>Todos os jogos</option><option>Com desconto</option><option>Preço baixo</option><option>Minha lista</option></select><ChevronDown size={15} /></label></div>
    <div className="results-row"><span><strong>{games.length}</strong> {games.length === 1 ? "jogo encontrado" : "jogos encontrados"}</span><span><span className="foot-dot" /> CATÁLOGO ATUALIZADO</span></div>
    {games.length ? <div className="game-grid catalog-grid">{games.map((game, index) => <GameCard key={game.id} game={game} index={index} owned={ownedIds.has(game.id)} onAcquire={onAcquire} />)}</div>
      : <div className="empty-panel"><Search size={25} /><strong>Nenhum jogo encontrado.</strong><span>Tente mudar a busca ou os filtros selecionados.</span></div>}
  </div>;
}

function Library({ games, onNavigate }: { games: (OwnedGame & { discountPercent: null })[]; onNavigate: (page: Page) => void }) {
  return <div className="content-page"><PageIntro eyebrow="O SEU UNIVERSO PARTICULAR" title={<>Seus jogos.<br /><span>Suas próximas conquistas.</span></>} description="Tudo o que você conquistou, reunido em um só lugar." />
    <div className="library-summary"><span className="mini-icon"><BookOpen size={17} /></span><span><strong>{games.length} {games.length === 1 ? "jogo" : "jogos"}</strong> na sua biblioteca</span><span className="library-summary-spacer" /><span className="library-summary-status"><span className="foot-dot" /> SINCRONIZADA</span></div>
    {games.length ? <div className="game-grid catalog-grid">{games.map((game, index) => <GameCard key={game.id} game={game} index={index} owned onAcquire={() => undefined} />)}</div>
      : <div className="empty-panel library-empty"><span className="empty-graphic"><BookOpen size={30} /></span><strong>Seu próximo jogo favorito ainda está por aí.</strong><span>Explore o catálogo e comece a construir sua biblioteca.</span><button className="btn-primary" onClick={() => onNavigate("catalog")}>Explorar jogos <ArrowRight size={15} /></button></div>}
  </div>;
}

function Promotions({ promotions, isAdmin, onCreate, onNavigate }: { promotions: Promotion[]; isAdmin: boolean; onCreate: () => void; onNavigate: (page: Page) => void }) {
  return <div className="content-page"><PageIntro eyebrow="SEU PRÓXIMO JOGO, POR MENOS" title={<>Boas aventuras.<br /><span>Melhores preços.</span></>} description="Ofertas por tempo limitado, escolhidas para você." action={isAdmin ? <button className="btn-primary" onClick={onCreate}><Plus size={16} /> Criar promoção</button> : undefined} />
    {promotions.length ? <div className="promotion-grid">{promotions.map((promo, index) => <article className={`promotion-card promotion-${index % 3}`} key={promo.id}><div className="promotion-art"><img src={picture(promo.gameTitle ?? "", 900)} alt="" /><span className="promotion-discount">−{promo.discountPercent}%<small>OFF</small></span><span className="promotion-spark"><BadgePercent size={24} /></span></div><div className="promotion-copy"><span className="section-eyebrow">OFERTA POR TEMPO LIMITADO</span><h3>{promo.name}</h3><p>{promo.description}</p><p className="promotion-validity">Válida até {new Date(promo.endsAt).toLocaleDateString("pt-BR")}</p><div className="promotion-bottom"><span><span className="foot-dot" /> {promo.gameTitle ?? "Em todo o catálogo"}</span><button className="text-link" onClick={() => onNavigate("catalog")}>Ver jogo <ArrowRight size={15} /></button></div></div></article>)}</div>
      : <div className="empty-panel"><BadgePercent size={26} /><strong>Nenhuma oferta ativa no momento.</strong><span>{isAdmin ? "Crie uma promoção para destacá-la no catálogo." : "Volte em breve para descobrir novas ofertas."}</span>{isAdmin && <button className="btn-primary" onClick={onCreate}><Plus size={15} /> Criar promoção</button>}</div>}
  </div>;
}

function UserManagement({ users, onUpdate }: { users: User[]; onUpdate: (user: User, changes: { role?: User["role"]; isActive?: boolean }) => void }) {
  return <div className="content-page"><PageIntro eyebrow="ADMINISTRAÇÃO DA PLATAFORMA" title={<>Sua comunidade.<br /><span>Seu espaço para cuidar.</span></>} description="Acompanhe contas, gerencie acessos e mantenha tudo em ordem." /><div className="users-panel"><div className="users-panel-head"><div><span className="section-eyebrow">CONTAS CADASTRADAS</span><h2>{users.length} jogadores</h2></div><span className="library-summary-status"><span className="foot-dot" /> DADOS ATUALIZADOS</span></div><div className="users-table-wrap"><table className="users-table"><thead><tr><th>JOGADOR</th><th>PAPEL</th><th>CADASTRO</th><th>STATUS</th><th>PERMISSÕES</th></tr></thead><tbody>{users.map((user) => <tr key={user.id}><td><div className="user-table-person"><span className="avatar">{initials(user.name)}</span><span><strong>{user.name}</strong><small>{user.email}</small></span></div></td><td><span className={`role-pill ${user.role === "Admin" ? "role-admin" : ""}`}>{user.role === "Admin" && <Shield size={12} />}{user.role}</span></td><td>{new Date(user.createdAt).toLocaleDateString("pt-BR")}</td><td><span className={`status-pill ${user.isActive ? "status-active" : ""}`}><span />{user.isActive ? "Ativa" : "Inativa"}</span></td><td><div className="user-actions">{user.role !== "Admin" && <button onClick={() => onUpdate(user, { role: "Admin" })}>Promover</button>}{user.role === "Admin" && <button onClick={() => onUpdate(user, { role: "User" })}>Rebaixar</button>}<button className={user.isActive ? "deactivate-action" : ""} onClick={() => onUpdate(user, { isActive: !user.isActive })}>{user.isActive ? "Desativar" : "Ativar"}</button></div></td></tr>)}</tbody></table></div></div></div>;
}

function PageIntro({ eyebrow, title, description, action }: { eyebrow: string; title: ReactNode; description: string; action?: ReactNode }) {
  return <div className="page-intro"><span className="section-eyebrow">{eyebrow}</span><div className="page-intro-row"><h1>{title}</h1>{action}</div><p>{description}</p></div>;
}

function FormDialog({ title, eyebrow, children, onSubmit, onCancel }: { title: string; eyebrow: string; children: ReactNode; onSubmit: (event: FormEvent<HTMLFormElement>) => void; onCancel: () => void }) {
  return <div className="form-dialog"><span className="section-eyebrow">{eyebrow}</span><h2>{title}</h2><form className="form-stack" onSubmit={onSubmit}>{children}<div className="dialog-actions"><button type="button" className="btn-ghost-dark" onClick={onCancel}>Cancelar</button><button type="submit" className="btn-primary">Salvar <ArrowRight size={15} /></button></div></form></div>;
}

function Modal({ children, onClose, wide = true }: { children: ReactNode; onClose: () => void; wide?: boolean }) {
  return <div className="modal-backdrop" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}><div className={`modal-card ${wide ? "" : "auth-modal"}`}>{children}</div></div>;
}

function pageTitle(page: Page) {
  return ({ dashboard: "Visão geral", catalog: "Explorar jogos", library: "Minha biblioteca", promotions: "Ofertas especiais", users: "Gerenciar usuários" })[page];
}

function initials(name: string) {
  return name.trim().split(/\s+/).slice(0, 2).map((part) => part[0]?.toUpperCase() ?? "").join("");
}

export default App;
