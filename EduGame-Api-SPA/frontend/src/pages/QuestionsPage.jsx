import { useEffect, useRef, useState } from "react";
import {
  createQuestion,
  deleteQuestion,
  getQuestion,
  getQuestions,
  login,
  register,
  updateQuestion,
} from "../services/questionsApi";
import { loadStudy } from "../services/studyApi";
import "./StudyPages.css";

const options = ["A", "B", "C", "D"];
const difficulties = ["Easy", "Medium", "Hard"];

function getErrorMessage(error, fallback) {
  const data = error.response?.data;
  const validationMessage = Object.values(data?.errors ?? {}).flat()[0];

  return validationMessage ?? data?.message ?? fallback;
}

export default function QuestionsPage({ token, setToken, subjectVersion, openSubjects }) {
  const editor = useRef(null);
  const [questions, setQuestions] = useState(null);
  const [subjects, setSubjects] = useState(null);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState(null);
  const [filters, setFilters] = useState({});
  const [listVersion, setListVersion] = useState(0);

  const savedSubjects = subjects?.token === token && subjects.version === subjectVersion
    ? subjects
    : null;
  const subjectNames = savedSubjects?.names ?? [];
  const legacySubject = editing?.subject && !subjectNames.includes(editing.subject)
    ? editing.subject
    : null;

  useEffect(() => {
    let active = true;

    getQuestions(token, filters)
      .then(rows => {
        if (active) setQuestions(rows);
      })
      .catch(() => {
        if (active) {
          setQuestions([]);
          setError("Could not load questions. Check that the API is running.");
        }
      });

    return () => { active = false; };
  }, [token, filters, listVersion]);

  useEffect(() => {
    if (!token) return;
    let active = true;

    loadStudy("subjects", token)
      .then(rows => {
        if (active) {
          const names = [...new Set(rows.map(subject => subject.name))];
          setSubjects({ token, version: subjectVersion, names });
        }
      })
      .catch(() => {
        if (active) setSubjects({ token, version: subjectVersion, error: true });
      });

    return () => { active = false; };
  }, [token, subjectVersion]);

  async function handleAccount(event) {
    event.preventDefault();
    const { email, password } = Object.fromEntries(new FormData(event.currentTarget));
    const registering = event.nativeEvent.submitter?.value === "register";

    setBusy(true);
    setError("");
    setMessage("");

    try {
      if (registering) {
        await register(email, password);
        setMessage("Account created. Click Sign in with the same email and password.");
      } else {
        setToken(await login(email, password));
        setMessage("Signed in.");
      }
    } catch (err) {
      setError(getErrorMessage(err, registering
        ? "Could not register. Check the email and password."
        : "Could not sign in. Check your email and password."));
    } finally {
      setBusy(false);
    }
  }

  async function saveQuestion(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const question = Object.fromEntries(new FormData(form));
    if (!savedSubjects || savedSubjects.error ||
        !(subjectNames.includes(question.subject) || question.subject === legacySubject)) return;

    setBusy(true);
    setError("");
    setMessage("");

    try {
      if (editing) {
        await updateQuestion(editing.id, question, token);
      } else {
        await createQuestion(question, token);
      }

      form.reset();
      setEditing(null);
      setMessage("Question saved.");
      setListVersion(version => version + 1);
    } catch (err) {
      setError(getErrorMessage(err, "Could not save the question."));
    } finally {
      setBusy(false);
    }
  }

  async function editQuestion(id) {
    setBusy(true);
    setError("");
    setMessage("");

    try {
      const question = await getQuestion(id, token);
      setEditing({ id, ...question });
      editor.current?.focus();
    } catch (err) {
      setError(getErrorMessage(err, "Could not open the question."));
    } finally {
      setBusy(false);
    }
  }

  async function removeQuestion(id) {
    if (!window.confirm("Delete this question?")) return;

    setBusy(true);
    setError("");
    setMessage("");

    try {
      await deleteQuestion(id, token);
      if (editing?.id === id) setEditing(null);
      setMessage("Question deleted.");
      setListVersion(version => version + 1);
    } catch (err) {
      setError(getErrorMessage(err, "Could not delete the question."));
    } finally {
      setBusy(false);
    }
  }

  function signOut() {
    setToken("");
    setEditing(null);
    setSubjects(null);
    setError("");
    setMessage("Signed out.");
  }

  const canChooseSubject = Boolean(savedSubjects && !savedSubjects.error &&
    (subjectNames.length > 0 || legacySubject));

  return (
    <main className="study-page">
      <header className="study-header">
        <h1>Questions</h1>
        {token && <button type="button" disabled={busy} onClick={signOut}>Sign out</button>}
      </header>
      {error && <p className="study-notice study-error" role="alert">{error}</p>}
      {message && <p className="study-notice" role="status">{message}</p>}

      <div className="study-layout">
        <section className="study-panel" aria-labelledby="question-editor">
          <h2 id="question-editor" ref={editor} tabIndex={-1}>
            {token ? (editing ? "Edit question" : "Create a question") : "Sign in or register"}
          </h2>
          {token ? (
            <form className="study-form" key={editing?.id ?? "new"} onSubmit={saveQuestion}>
              <label className="study-field">
                Question
                <textarea name="questionText" defaultValue={editing?.questionText ?? ""} required maxLength={250} rows={3} />
              </label>
              <div className="study-fields">
                {options.map(option => (
                  <label className="study-field" key={option}>
                    Option {option}
                    <input name={"option" + option} defaultValue={editing?.["option" + option] ?? ""} required />
                  </label>
                ))}
              </div>
              <div className="study-fields">
                <label className="study-field">
                  Correct option
                  <select name="correctOption" required defaultValue={editing?.correctOption ?? ""}>
                    <option value="" disabled>Choose an option</option>
                    {options.map(option => <option key={option}>{option}</option>)}
                  </select>
                </label>
                <label className="study-field">
                  Difficulty
                  <select name="difficulty" defaultValue={editing?.difficulty ?? "Easy"}>
                    {difficulties.map(level => <option key={level}>{level}</option>)}
                  </select>
                </label>
              </div>
              <label className="study-field">
                Subject
                <select
                  key={`${subjectVersion}-${Boolean(savedSubjects)}`}
                  name="subject"
                  required
                  defaultValue={editing?.subject ?? ""}
                  disabled={busy || !canChooseSubject}
                >
                  <option value="" disabled>Choose a subject</option>
                  {legacySubject && <option value={legacySubject}>{legacySubject} (current)</option>}
                  {subjectNames.map(name => <option key={name} value={name}>{name}</option>)}
                </select>
              </label>
              {!savedSubjects && <p className="study-help" role="status">Loading subjects…</p>}
              {savedSubjects?.error && (
                <p className="study-help" role="alert">Could not load your subjects. Check the API connection or sign in again.</p>
              )}
              {savedSubjects?.names?.length === 0 && (
                <p className="study-help">Create a subject before adding a new question.</p>
              )}
              <div className="study-actions">
                <button className="study-primary" type="submit" disabled={busy || !canChooseSubject}>Save question</button>
                {editing && <button type="button" disabled={busy} onClick={() => setEditing(null)}>Cancel</button>}
                {savedSubjects?.names?.length === 0 && (
                  <button type="button" disabled={busy} onClick={openSubjects}>Manage subjects</button>
                )}
              </div>
            </form>
          ) : (
            <form className="study-form" onSubmit={handleAccount}>
              <label className="study-field">Email <input name="email" type="email" autoComplete="email" required /></label>
              <label className="study-field">Password <input name="password" type="password" required /></label>
              <div className="study-actions">
                <button className="study-primary" type="submit" value="login" disabled={busy}>Sign in</button>
                <button type="submit" value="register" disabled={busy}>Register</button>
              </div>
            </form>
          )}
        </section>

        <section className="study-panel" aria-labelledby="question-list">
          <h2 id="question-list">Question list</h2>
          <form className="study-form study-filters" onSubmit={event => {
            event.preventDefault();
            setError("");
            setFilters(Object.fromEntries(new FormData(event.currentTarget)));
          }} onReset={() => setFilters({})}>
            <label className="study-field">Search <input name="text" /></label>
            <div className="study-fields">
              <label className="study-field">Subject <input name="subject" /></label>
              <label className="study-field">
                Difficulty
                <select name="difficulty">
                  <option value="">All difficulties</option>
                  {difficulties.map(level => <option key={level}>{level}</option>)}
                </select>
              </label>
            </div>
            <div className="study-actions">
              <button type="submit" disabled={busy}>Apply filters</button>
              <button type="reset" disabled={busy}>Clear</button>
            </div>
          </form>
          {!questions && <p className="study-help" role="status">Loading questions…</p>}
          {questions?.length === 0 && !error && <p className="study-help">No questions match these filters.</p>}
          {questions?.length > 0 && (
            <ul className="study-list">
              {questions.map(question => (
                <li key={question.id}>
                  <div className="study-row-content">
                    <h3>{question.questionText}</h3>
                    <div className="study-tags">
                      <span>{question.subject}</span>
                      <span>{question.difficulty}</span>
                    </div>
                  </div>
                  {token && question.canEdit && (
                    <div className="study-actions">
                      <button type="button" disabled={busy} onClick={() => editQuestion(question.id)}>Edit</button>
                      <button className="study-danger" type="button" disabled={busy} onClick={() => removeQuestion(question.id)}>Delete</button>
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </main>
  );
}
