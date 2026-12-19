import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  getBlockedIpsSummary,
  listBlockedIps,
  listLoginAttempts,
  toOrdering,
  type BlockedIpOrderBy,
  type BlockedIpSource,
  type LoginAttemptOrderBy,
  type OrderDir
} from "../api";

const PAGE_SIZE = 20;
const SOURCE_LABEL: Record<BlockedIpSource, string> = {
  manual: "Manual",
  firehol: "FireHOL",
  ambos: "Ambos"
};

type SecurityView = "login-log" | "blocked-ips";

function formatDateTime(value: string | null | undefined): string {
  if (!value) return "-";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleString();
}

function orderingMark(orderBy: string, orderDir: OrderDir, field: string): string {
  if (orderBy !== field) return "";
  return orderDir === "asc" ? " ↑" : " ↓";
}

function nextOrder<T extends string>(currentBy: T, currentDir: OrderDir, field: T): { orderBy: T; orderDir: OrderDir } {
  if (currentBy === field) {
    return { orderBy: field, orderDir: currentDir === "asc" ? "desc" : "asc" };
  }
  return { orderBy: field, orderDir: "asc" };
}

function Pagination({
  page,
  totalPages,
  onPage
}: {
  page: number;
  totalPages: number;
  onPage: (page: number) => void;
}) {
  if (totalPages <= 1) return null;
  return (
    <div className="security-pagination">
      <button type="button" className="btn-secondary btn-sm" disabled={page <= 1} onClick={() => onPage(Math.max(1, page - 1))}>
        Anterior
      </button>
      <span className="muted-text">
        Página {page} de {totalPages}
      </span>
      <button
        type="button"
        className="btn-secondary btn-sm"
        disabled={page >= totalPages}
        onClick={() => onPage(Math.min(totalPages, page + 1))}
      >
        Próxima
      </button>
    </div>
  );
}

function LoginAccessLog() {
  const [page, setPage] = useState(1);
  const [orderBy, setOrderBy] = useState<LoginAttemptOrderBy>("occurredAt");
  const [orderDir, setOrderDir] = useState<OrderDir>("desc");
  const [usernameInput, setUsernameInput] = useState("");
  const [ipInput, setIpInput] = useState("");
  const [httpStatusInput, setHttpStatusInput] = useState("");
  const [username, setUsername] = useState("");
  const [ip, setIp] = useState("");
  const [httpStatus, setHttpStatus] = useState("");
  const [success, setSuccess] = useState("");

  useEffect(() => {
    const timeout = window.setTimeout(() => {
      setUsername(usernameInput.trim());
      setIp(ipInput.trim());
      setHttpStatus(httpStatusInput.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timeout);
  }, [usernameInput, ipInput, httpStatusInput]);

  const parsedHttpStatus = httpStatus ? Number(httpStatus) : undefined;
  const attempts = useQuery({
    queryKey: ["security", "login-attempts", page, username, ip, success, httpStatus, orderBy, orderDir],
    queryFn: () =>
      listLoginAttempts({
        page,
        pageSize: PAGE_SIZE,
        username: username || undefined,
        ip: ip || undefined,
        success: success === "" ? undefined : success === "true",
        httpStatus: parsedHttpStatus !== undefined && Number.isFinite(parsedHttpStatus) ? parsedHttpStatus : undefined,
        ordering: toOrdering(orderBy, orderDir)
      })
  });

  const total = attempts.data?.count ?? 0;
  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));
  const items = attempts.data?.items ?? [];

  function handleOrder(field: LoginAttemptOrderBy) {
    const next = nextOrder(orderBy, orderDir, field);
    setOrderBy(next.orderBy);
    setOrderDir(next.orderDir);
    setPage(1);
  }

  return (
    <section className="settings-card">
      <div className="settings-card-header">
        <div>
          <h2>Log de acesso</h2>
          <p className="muted-text">Tentativas de login registradas no sistema.</p>
        </div>
      </div>

      <div className="security-filters">
        <label className="form-label">
          Login
          <input
            value={usernameInput}
            onChange={event => setUsernameInput(event.target.value)}
            placeholder="Filtrar por login"
          />
        </label>
        <label className="form-label">
          IP
          <input value={ipInput} onChange={event => setIpInput(event.target.value)} placeholder="Filtrar por IP" />
        </label>
        <label className="form-label">
          Resultado
          <select
            value={success}
            onChange={event => {
              setSuccess(event.target.value);
              setPage(1);
            }}
          >
            <option value="">Todos</option>
            <option value="true">Sucesso</option>
            <option value="false">Falha</option>
          </select>
        </label>
        <label className="form-label">
          Status HTTP
          <input
            value={httpStatusInput}
            onChange={event => setHttpStatusInput(event.target.value)}
            placeholder="Ex.: 401"
            inputMode="numeric"
          />
        </label>
      </div>

      {attempts.error && <p className="error">{attempts.error.message}</p>}
      {attempts.isLoading ? (
        <p className="status-message">Carregando tentativas de login...</p>
      ) : items.length === 0 ? (
        <p className="status-message">Nenhuma tentativa de login encontrada.</p>
      ) : (
        <>
          <div className="users-table-wrapper security-table-wrap">
            <table className="users-table">
              <thead>
                <tr>
                  <th>
                    <button type="button" onClick={() => handleOrder("occurredAt")}>
                      Horário{orderingMark(orderBy, orderDir, "occurredAt")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("ip")}>
                      IP{orderingMark(orderBy, orderDir, "ip")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("username")}>
                      Login{orderingMark(orderBy, orderDir, "username")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("success")}>
                      Resultado{orderingMark(orderBy, orderDir, "success")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("httpStatus")}>
                      Status{orderingMark(orderBy, orderDir, "httpStatus")}
                    </button>
                  </th>
                </tr>
              </thead>
              <tbody>
                {items.map(item => (
                  <tr key={item.id}>
                    <td className="security-nowrap">{formatDateTime(item.occurredAt)}</td>
                    <td>{item.ip || "-"}</td>
                    <td>{item.username || "-"}</td>
                    <td>
                      <span className={item.success ? "security-result-ok" : "security-result-fail"}>
                        {item.success ? "Sucesso" : "Falha"}
                      </span>
                    </td>
                    <td>{item.httpStatusLabel || item.httpStatus || "-"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} totalPages={totalPages} onPage={setPage} />
        </>
      )}
    </section>
  );
}

function BlockedIps() {
  const [page, setPage] = useState(1);
  const [orderBy, setOrderBy] = useState<BlockedIpOrderBy>("lastSeenAt");
  const [orderDir, setOrderDir] = useState<OrderDir>("desc");
  const [ipInput, setIpInput] = useState("");
  const [ip, setIp] = useState("");
  const [source, setSource] = useState("");

  useEffect(() => {
    const timeout = window.setTimeout(() => {
      setIp(ipInput.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timeout);
  }, [ipInput]);

  const summary = useQuery({
    queryKey: ["security", "blocked-ips-summary"],
    queryFn: getBlockedIpsSummary
  });
  const blocked = useQuery({
    queryKey: ["security", "blocked-ips", page, ip, source, orderBy, orderDir],
    queryFn: () =>
      listBlockedIps({
        page,
        pageSize: PAGE_SIZE,
        ip: ip || undefined,
        source: source === "" ? undefined : (source as BlockedIpSource),
        ordering: toOrdering(orderBy, orderDir)
      })
  });

  const total = blocked.data?.count ?? 0;
  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));
  const items = blocked.data?.items ?? [];

  function handleOrder(field: BlockedIpOrderBy) {
    const next = nextOrder(orderBy, orderDir, field);
    setOrderBy(next.orderBy);
    setOrderDir(next.orderDir);
    setPage(1);
  }

  return (
    <section className="settings-card">
      <div className="settings-card-header">
        <div>
          <h2>IPs bloqueados</h2>
          <p className="muted-text">Tentativas barradas pelo nginx antes de chegar na aplicação.</p>
        </div>
      </div>

      <div className="kpi-banner security-summary">
        <div className="kpi-card">
          <span className="kpi-label">IPs únicos</span>
          <strong className="kpi-value">{summary.isLoading ? "..." : (summary.data?.ipsUnicos ?? 0)}</strong>
        </div>
        <div className="kpi-card">
          <span className="kpi-label">IPs nas últimas 24h</span>
          <strong className="kpi-value">{summary.isLoading ? "..." : (summary.data?.hits24h ?? 0)}</strong>
        </div>
      </div>

      <div className="security-filters">
        <label className="form-label">
          IP
          <input value={ipInput} onChange={event => setIpInput(event.target.value)} placeholder="Filtrar por IP" />
        </label>
        <label className="form-label">
          Origem
          <select
            value={source}
            onChange={event => {
              setSource(event.target.value);
              setPage(1);
            }}
          >
            <option value="">Todas</option>
            <option value="manual">Manual</option>
            <option value="firehol">FireHOL</option>
            <option value="ambos">Ambos</option>
          </select>
        </label>
      </div>

      {summary.error && <p className="error">{summary.error.message}</p>}
      {blocked.error && <p className="error">{blocked.error.message}</p>}
      {blocked.isLoading ? (
        <p className="status-message">Carregando IPs bloqueados...</p>
      ) : items.length === 0 ? (
        <p className="status-message">Nenhum IP bloqueado encontrado.</p>
      ) : (
        <>
          <div className="users-table-wrapper security-table-wrap">
            <table className="users-table">
              <thead>
                <tr>
                  <th>
                    <button type="button" onClick={() => handleOrder("ip")}>
                      IP{orderingMark(orderBy, orderDir, "ip")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("source")}>
                      Origem{orderingMark(orderBy, orderDir, "source")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("hitCount")}>
                      Tentativas{orderingMark(orderBy, orderDir, "hitCount")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("firstSeenAt")}>
                      Primeiro visto{orderingMark(orderBy, orderDir, "firstSeenAt")}
                    </button>
                  </th>
                  <th>
                    <button type="button" onClick={() => handleOrder("lastSeenAt")}>
                      Último visto{orderingMark(orderBy, orderDir, "lastSeenAt")}
                    </button>
                  </th>
                  <th>Última URI</th>
                </tr>
              </thead>
              <tbody>
                {items.map(item => (
                  <tr key={item.id}>
                    <td>{item.ip}</td>
                    <td>{SOURCE_LABEL[item.source] ?? item.source}</td>
                    <td>{item.hitCount}</td>
                    <td className="security-nowrap">{formatDateTime(item.firstSeenAt)}</td>
                    <td className="security-nowrap">{formatDateTime(item.lastSeenAt)}</td>
                    <td className="security-uri" title={item.lastUri ?? undefined}>
                      {item.lastUri || "-"}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} totalPages={totalPages} onPage={setPage} />
        </>
      )}
    </section>
  );
}

export function Security() {
  const [view, setView] = useState<SecurityView>("login-log");

  return (
    <div className="settings-container">
      <section className="registration-menu" aria-label="Consultas de segurança">
        <button
          type="button"
          className={`registration-menu-card ${view === "login-log" ? "selected" : ""}`}
          onClick={() => setView("login-log")}
        >
          <strong>Log de acesso</strong>
          <span>Consulte tentativas de login registradas.</span>
        </button>
        <button
          type="button"
          className={`registration-menu-card ${view === "blocked-ips" ? "selected" : ""}`}
          onClick={() => setView("blocked-ips")}
        >
          <strong>IPs bloqueados</strong>
          <span>Consulte IPs barrados pelo nginx.</span>
        </button>
      </section>

      {view === "login-log" ? <LoginAccessLog /> : <BlockedIps />}
    </div>
  );
}
