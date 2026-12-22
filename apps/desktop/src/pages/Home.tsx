import { useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  downloadOrganizationExport,
  importProcesses,
  listOrganizations,
  listProcesses,
  listSuborganizations,
  User,
  type Process
} from "../api";

function ProcessCard({ process, onOpen }: { process: Process; onOpen: (process: Process) => void }) {
  return (
    <button type="button" className="process-card" onClick={() => onOpen(process)}>
      <strong className="process-card-title">{process.name}</strong>
      <span className="process-card-file">{process.suborganizationName}</span>
      <small className="process-card-date">Atualizado em {new Date(process.updatedAt).toLocaleString()}</small>
    </button>
  );
}

const recentProcessesStorageKey = "gaia.recentProcesses";

function getImportFileKey(file: File) {
  return `${file.name}-${file.size}-${file.lastModified}`;
}

export function Home({ user, onOpen }: { user: User; onOpen: (id: string) => void }) {
  const queryClient = useQueryClient();
  const importFileInputRef = useRef<HTMLInputElement>(null);
  const [selectedOrganizationId, setSelectedOrganizationId] = useState<string>();
  const [isImportOpen, setIsImportOpen] = useState(false);
  const [importOrganizationId, setImportOrganizationId] = useState("");
  const [importSuborganizationId, setImportSuborganizationId] = useState("");
  const [importFiles, setImportFiles] = useState<File[]>([]);
  const [importProgress, setImportProgress] = useState<string>();
  const [isDownloadingOrganization, setIsDownloadingOrganization] = useState(false);
  const [downloadError, setDownloadError] = useState<string>();
  const [recentProcessIds, setRecentProcessIds] = useState<string[]>(() => {
    try {
      const stored = JSON.parse(localStorage.getItem(recentProcessesStorageKey) ?? "[]") as unknown;
      return Array.isArray(stored) ? stored.filter((id): id is string => typeof id === "string").slice(0, 5) : [];
    } catch {
      return [];
    }
  });

  const processes = useQuery({ queryKey: ["processes"], queryFn: listProcesses });
  const organizations = useQuery({ queryKey: ["organizations"], queryFn: listOrganizations });
  const suborganizations = useQuery({
    queryKey: ["suborganizations", importOrganizationId],
    queryFn: () => listSuborganizations(importOrganizationId),
    enabled: Boolean(importOrganizationId)
  });
  const importer = useMutation({
    mutationFn: () => importProcesses(importFiles, importSuborganizationId, (completed, total) => {
      setImportProgress(total > 1 ? `Importando ${completed} de ${total}...` : "Importando...");
    }),
    onSuccess: processes => {
      void queryClient.invalidateQueries({ queryKey: ["processes"] });
      setIsImportOpen(false);
      setImportFiles([]);
      setImportProgress(undefined);
      setImportOrganizationId("");
      setImportSuborganizationId("");
      if (processes.length === 1) onOpen(processes[0].id);
    },
    onError: () => {
      void queryClient.invalidateQueries({ queryKey: ["processes"] });
      setImportProgress(undefined);
    }
  });

  const activeOrganizations = organizations.data?.filter(item => item.isActive) ?? [];
  const selectedProcesses = processes.data?.filter(process => process.organizationId === selectedOrganizationId) ?? [];
  const recentProcesses = processes.data
    ? [
        ...recentProcessIds.map(id => processes.data?.find(process => process.id === id)).filter((process): process is Process => Boolean(process)),
        ...processes.data.filter(process => !recentProcessIds.includes(process.id))
      ].slice(0, 5)
    : [];
  const totalTasks = processes.data?.reduce((acc, process) => acc + process.taskCount, 0) ?? 0;

  function openImport() {
    setImportOrganizationId("");
    setImportSuborganizationId("");
    setImportFiles([]);
    setImportProgress(undefined);
    importer.reset();
    setIsImportOpen(true);
  }

  function addImportFile(file: File) {
    const fileKey = getImportFileKey(file);
    setImportFiles(current => (
      current.some(item => getImportFileKey(item) === fileKey) ? current : [...current, file]
    ));
  }

  function removeImportFile(fileKey: string) {
    setImportFiles(current => current.filter(item => getImportFileKey(item) !== fileKey));
  }

  function openProcess(process: Process) {
    const storedIds = JSON.parse(localStorage.getItem(recentProcessesStorageKey) ?? "[]") as unknown;
    const recentIds = Array.isArray(storedIds) ? storedIds.filter((id): id is string => typeof id === "string") : [];
    localStorage.setItem(
      recentProcessesStorageKey,
      JSON.stringify([process.id, ...recentIds.filter(id => id !== process.id)].slice(0, 5))
    );
    setRecentProcessIds([process.id, ...recentIds.filter(id => id !== process.id)].slice(0, 5));
    onOpen(process.id);
  }

  async function downloadSelectedOrganization() {
    if (!selectedOrganizationId) return;
    setIsDownloadingOrganization(true);
    setDownloadError(undefined);
    try {
      const result = await downloadOrganizationExport(selectedOrganizationId);
      const url = URL.createObjectURL(result.blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = result.fileName ?? "organizacao-bpmn.zip";
      link.click();
      URL.revokeObjectURL(url);
    } catch (error) {
      setDownloadError(error instanceof Error ? error.message : "Não foi possível baixar a organização.");
    } finally {
      setIsDownloadingOrganization(false);
    }
  }

  return (
    <div className="home-container">
      <div className="kpi-banner">
        <div className="kpi-card">
          <span className="kpi-label">Organizações</span>
          <strong className="kpi-value">{activeOrganizations.length}</strong>
        </div>
        <div className="kpi-card">
          <span className="kpi-label">Processos mapeados</span>
          <strong className="kpi-value">{processes.data?.length ?? 0}</strong>
        </div>
        <div className="kpi-card">
          <span className="kpi-label">Tasks totais</span>
          <strong className="kpi-value">{totalTasks}</strong>
        </div>
        {user.role === "Admin" && (
          <button type="button" className="btn-primary import-button" onClick={openImport}>
            + Importar BPMN
          </button>
        )}
      </div>

      {processes.error && <p className="error">{processes.error.message}</p>}
      {organizations.error && <p className="error">{organizations.error.message}</p>}
      {downloadError && <p className="error">{downloadError}</p>}
      {processes.isLoading && <p className="status-message">Carregando processos...</p>}

      <section className="home-section">
        <div className="home-section-header">
          <div>
            <h2>Organizações</h2>
            <p className="muted-text">Selecione uma organização para visualizar seus BPMNs.</p>
          </div>
        </div>
        <div className="organization-grid">
          {activeOrganizations.map(organization => (
            <button
              type="button"
              className={`organization-card ${selectedOrganizationId === organization.id ? "selected" : ""}`}
              key={organization.id}
              onClick={() => setSelectedOrganizationId(organization.id)}
            >
              <strong>{organization.name}</strong>
              <span>{processes.data?.filter(process => process.organizationId === organization.id).length ?? 0} BPMN(s)</span>
            </button>
          ))}
        </div>
        {!organizations.isLoading && activeOrganizations.length === 0 && (
          <div className="empty-state-card">
            <h3>Nenhuma organização cadastrada</h3>
            <p className="muted-text">Cadastre uma organização para começar a organizar seus BPMNs.</p>
          </div>
        )}
      </section>

      {selectedOrganizationId && (
        <section className="home-section">
          <div className="home-section-header">
            <div>
              <h2>{activeOrganizations.find(item => item.id === selectedOrganizationId)?.name}</h2>
              <p className="muted-text">BPMNs desta organização.</p>
            </div>
            <div className="home-section-actions">
              <button
                type="button"
                className="btn-primary btn-sm"
                onClick={() => void downloadSelectedOrganization()}
                disabled={isDownloadingOrganization}
              >
                {isDownloadingOrganization ? "Baixando..." : "Baixar ZIP"}
              </button>
              <button type="button" className="btn-secondary btn-sm" onClick={() => setSelectedOrganizationId(undefined)}>
                Mostrar todas
              </button>
            </div>
          </div>
          {selectedProcesses.length > 0 ? (
            <div className="process-grid">
              {selectedProcesses.map(process => <ProcessCard key={process.id} process={process} onOpen={openProcess} />)}
            </div>
          ) : (
            <div className="empty-state-card"><p className="muted-text">Nenhum BPMN nesta organização.</p></div>
          )}
        </section>
      )}

      {!selectedOrganizationId && (
      <section className="home-section">
        <div className="home-section-header">
          <div>
            <h2>Mais recentes</h2>
            <p className="muted-text">Os cinco BPMNs abertos ou atualizados mais recentemente.</p>
          </div>
        </div>
        {recentProcesses.length > 0 ? (
          <div className="process-grid">
            {recentProcesses.map(process => <ProcessCard key={process.id} process={process} onOpen={openProcess} />)}
          </div>
        ) : (
          <div className="empty-state-card">
            <h3>Nenhum BPMN importado ainda</h3>
            <p className="muted-text">Use o botão “Importar BPMN” para carregar seu primeiro diagrama.</p>
          </div>
        )}
      </section>
      )}

      {isImportOpen && (
        <div className="modal-backdrop" role="presentation" onMouseDown={event => {
          if (event.target === event.currentTarget) setIsImportOpen(false);
        }}>
          <section className="modal-card" role="dialog" aria-modal="true" aria-labelledby="import-title">
            <div className="modal-header">
              <div>
                <h2 id="import-title">Importar BPMN</h2>
                <p className="muted-text">Escolha a organização, o órgão e um ou mais arquivos BPMN.</p>
              </div>
              <button type="button" className="modal-close" aria-label="Fechar" onClick={() => setIsImportOpen(false)}>×</button>
            </div>
            <div className="modal-form">
              <label className="form-label">
                Organização
                <select value={importOrganizationId} onChange={event => {
                  setImportOrganizationId(event.target.value);
                  setImportSuborganizationId("");
                }}>
                  <option value="">Selecione a organização</option>
                  {activeOrganizations.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
                </select>
              </label>
              <label className="form-label">
                Órgão
                <select value={importSuborganizationId} disabled={!importOrganizationId} onChange={event => setImportSuborganizationId(event.target.value)}>
                  <option value="">Selecione o órgão</option>
                  {suborganizations.data?.filter(item => item.isActive).map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
                </select>
              </label>
              <div className="import-files-field">
                <div className="import-files-header">
                  <span className="import-files-label">
                    Arquivos BPMN{importFiles.length > 0 ? ` (${importFiles.length})` : ""}
                  </span>
                  <button
                    type="button"
                    className="btn-secondary btn-sm"
                    disabled={importer.isPending}
                    onClick={() => importFileInputRef.current?.click()}
                  >
                    {importFiles.length > 0 ? "+ Adicionar outro arquivo" : "+ Escolher arquivo"}
                  </button>
                  <input
                    ref={importFileInputRef}
                    hidden
                    type="file"
                    accept=".bpmn"
                    onChange={event => {
                      const file = event.target.files?.[0];
                      if (file) addImportFile(file);
                      event.target.value = "";
                    }}
                  />
                </div>
                {importFiles.length === 0 ? (
                  <p className="muted-text import-files-empty">Nenhum arquivo escolhido.</p>
                ) : (
                  <ul className="import-file-list">
                    {importFiles.map(file => {
                      const fileKey = getImportFileKey(file);
                      return (
                        <li key={fileKey} className="import-file-item">
                          <span className="import-file-name" title={file.name}>{file.name}</span>
                          <button
                            type="button"
                            className="import-file-remove"
                            aria-label={`Remover ${file.name}`}
                            disabled={importer.isPending}
                            onClick={() => removeImportFile(fileKey)}
                          >
                            ×
                          </button>
                        </li>
                      );
                    })}
                  </ul>
                )}
              </div>
            </div>
            {importer.error && <p className="error">{importer.error.message}</p>}
            <div className="modal-actions">
              <button type="button" className="btn-secondary" onClick={() => setIsImportOpen(false)}>Cancelar</button>
              <button
                type="button"
                className="btn-primary"
                disabled={importer.isPending || !importSuborganizationId || importFiles.length === 0}
                onClick={() => {
                  setImportProgress(importFiles.length > 1 ? `Importando 0 de ${importFiles.length}...` : "Importando...");
                  importer.mutate();
                }}
              >
                {importer.isPending
                  ? (importProgress ?? "Importando...")
                  : importFiles.length > 1 ? `Importar ${importFiles.length} BPMNs` : "Importar BPMN"}
              </button>
            </div>
          </section>
        </div>
      )}
    </div>
  );
}
