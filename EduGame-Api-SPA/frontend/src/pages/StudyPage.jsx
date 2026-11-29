import { useEffect, useRef, useState } from "react";
import { loadStudy, saveStudy, deleteStudy } from "../services/studyApi";
import "./StudyPages.css";

const empty = { name: "", subjectIds: [] };

export default function StudyPage({
  resource, token, openQuestions, openSubjects, onPlay, starting, onSubjectsChange,
}) {
  const isAdventure = resource === "adventures";
  const editor = useRef(null);
  const [rows, setRows] = useState(null);
  const [subjects, setSubjects] = useState(null);
  const [draft, setDraft] = useState(empty);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const disabled = busy || starting;

  useEffect(() => {
    if (!token) return;
    let active = true;

    Promise.all([
      loadStudy(resource, token),
      isAdventure ? loadStudy("subjects", token) : Promise.resolve([]),
    ]).then(([items, availableSubjects]) => {
      if (active) {
        setRows(items);
        setSubjects(availableSubjects);
      }
    }).catch(() => {
      if (active) {
        setRows([]);
        setError("Could not load the list. Check your sign-in and API connection.");
      }
    });

    return () => { active = false; };
  }, [resource, token, isAdventure]);

  async function save(event) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      await saveStudy(resource, draft, token);
      if (!isAdventure) onSubjectsChange();
      setDraft(empty);
      setRows(await loadStudy(resource, token));
    } catch (err) {
      const data = err.response?.data;
      setError(Object.values(data?.errors ?? {}).flat()[0] ?? data?.message ?? "Could not complete the save. Check your list before retrying.");
    } finally {
      setBusy(false);
    }
  }

  async function remove(id) {
    if (!window.confirm("Delete this item?")) return;
    setBusy(true);
    setError("");
    try {
      await deleteStudy(resource, id, token);
      if (!isAdventure) onSubjectsChange();
      setRows(previous => previous.filter(row => row.id !== id));
      if (draft.id === id) setDraft(empty);
    } catch {
      setError("Could not delete the item.");
    } finally {
      setBusy(false);
    }
  }

  function edit(row) {
    setDraft(row);
    editor.current?.focus();
  }

  const title = isAdventure ? "Adventures" : "Subjects";
  const item = isAdventure ? "adventure" : "subject";

  return (
    <main className="study-page">
      <header className="study-header">
        <h1>{title}</h1>
        {token && isAdventure && (
          <div className="study-actions">
            <button type="button" disabled={disabled} onClick={openSubjects}>Manage subjects</button>
            <button type="button" disabled={disabled} onClick={openQuestions}>Manage questions</button>
          </div>
        )}
      </header>
      {error && <p className="study-notice study-error" role="alert">{error}</p>}

      {token ? (
        <div className="study-layout">
          <section className="study-panel" aria-labelledby="study-editor">
            <h2 id="study-editor" ref={editor} tabIndex={-1}>
              {draft.id ? "Edit" : "Create"} {item}
            </h2>
            <form onSubmit={save}>
              <fieldset className="study-form" disabled={disabled}>
                <label className="study-field">
                  Name
                  <input value={draft.name} maxLength={100} required
                    onChange={event => setDraft({ ...draft, name: event.target.value })} />
                </label>
                {isAdventure && (
                  <fieldset className="study-options">
                    <legend>Subjects to practise</legend>
                    {!subjects && !error && <p className="study-help" role="status">Loading subjects…</p>}
                    {subjects?.length === 0 && <p className="study-help">Create subjects first to add them to an adventure.</p>}
                    {subjects?.map(subject => (
                      <label className="study-check" key={subject.id}>
                        <input type="checkbox" checked={draft.subjectIds.includes(subject.id)}
                          onChange={event => setDraft({
                            ...draft,
                            subjectIds: event.target.checked
                              ? [...draft.subjectIds, subject.id]
                              : draft.subjectIds.filter(id => id !== subject.id),
                          })} />
                        {subject.name}
                      </label>
                    ))}
                  </fieldset>
                )}
                <div className="study-actions">
                  <button className="study-primary" type="submit">Save {item}</button>
                  {draft.id && <button type="button" onClick={() => setDraft(empty)}>Cancel</button>}
                </div>
              </fieldset>
            </form>
          </section>

          <section className="study-panel" aria-labelledby="study-list">
            <h2 id="study-list">Your {resource}</h2>
            {!rows && <p className="study-help" role="status">Loading {resource}…</p>}
            {rows?.length === 0 && !error && <p className="study-help">You haven’t created any {resource} yet.</p>}
            {rows?.length > 0 && (
              <ul className="study-list">
                {rows.map(row => (
                  <li key={row.id}>
                    <div className="study-row-content">
                      <h3>{row.name}</h3>
                      {isAdventure && row.subjectIds.length > 0 && (
                        <div className="study-tags">
                          {subjects.filter(subject => row.subjectIds.includes(subject.id)).map(subject => (
                            <span key={subject.id}>{subject.name}</span>
                          ))}
                        </div>
                      )}
                    </div>
                    <div className="study-actions">
                      {isAdventure && (
                        <button className="study-primary" type="button" disabled={disabled} onClick={() => onPlay(row)}>Play</button>
                      )}
                      <button type="button" disabled={disabled} onClick={() => edit(row)}>Edit</button>
                      <button className="study-danger" type="button" disabled={disabled} onClick={() => remove(row.id)}>Delete</button>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      ) : (
        <section className="study-panel study-sign-in">
          <p className="study-help">Sign in to manage your {resource}.</p>
          <button className="study-primary" type="button" onClick={openQuestions}>Go to sign in</button>
        </section>
      )}
    </main>
  );
}
