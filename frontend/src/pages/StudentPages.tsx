import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { Empty, Notice, duration } from '../components/Feedback'
import { ResultView } from '../components/ResultView'
import { PuzzleBoard } from '../components/PuzzleBoard'
import { useData } from '../hooks/useData'
import { go } from '../hooks/usePath'
import { useVisibilityGuard, type FocusSource } from '../hooks/useVisibilityGuard'
import { ApiError, api, message, refreshCsrf } from '../services/api'
import {
    attemptName,
    difficultyList,
    difficultyName,
    optionName,
    type Assignment,
    type Attempt,
    type PuzzleState,
    type Result,
    type Slot,
} from '../types/school'

const assignments = '/student/assignments'
const focusRule = 'Работа завершится автоматически после трёх уходов со вкладки или потерь фокуса в сумме.'

export function StudentPages({ path }: { path: string }) {
    const match = path.match(/^\/(work|result|puzzle)\/(\d+)$/)
    if (match) {
        const [, page, id] = match
        if (page === 'work') return <WorkPage key={path} id={Number(id)} />
        if (page === 'result') return <StudentResult key={path} id={Number(id)} />
        return <PuzzlePage key={path} id={Number(id)} />
    }
    return <StudentHome />
}

function StudentHome() {
    const data = useData<Assignment[]>(assignments)
    return (
        <>
            <h1>Мои самостоятельные</h1>
            <Notice text={data.error} error />
            {data.data?.length === 0 && <Empty>У вас пока нет назначенных работ.</Empty>}
            <div className="work-list">
                {data.data?.map((item) => {
                    const completed =
                        item.status !== null &&
                        item.status !== 'InProgress' &&
                        item.status !== 'ResumePending'
                    return (
                        <article className="work-row" key={item.assignmentId}>
                            <div>
                                <h2>{item.title}</h2>
                                <p className="muted">
                                    {difficultyList(item.allowedDifficulties)} ·{' '}
                                    {item.status ? attemptName[item.status] : 'Не начата'}
                                </p>
                            </div>
                            <div className="actions">
                                <a
                                    className="button"
                                    href={`#/${completed ? 'result' : 'work'}/${item.assignmentId}`}
                                >
                                    {completed ? 'Результаты' : item.status ? 'Продолжить' : 'Открыть'}
                                </a>
                                {completed && (
                                    <a className="button secondary" href={`#/puzzle/${item.assignmentId}`}>
                                        Пазл
                                    </a>
                                )}
                            </div>
                        </article>
                    )
                })}
            </div>
        </>
    )
}

function WorkPage({ id }: { id: number }) {
    const assignmentApiPath = `${assignments}/${id}`
    const [attempt, setAttempt] = useState<Attempt>()
    const [loading, setLoading] = useState(true)
    const [busy, setBusy] = useState(false)
    const [error, setError] = useState('')
    const [serverOffset, setServerOffset] = useState(0)
    const [now, setNow] = useState(Date.now)
    const requestInProgress = useRef(false)
    const finishDialog = useRef<HTMLDialogElement>(null)
    const revision = useRef(0)
    const applyAttempt = useCallback((data: Attempt) => {
        setServerOffset(Date.parse(data.serverTime) - Date.now())
        setNow(Date.now())
        setAttempt(data)
    }, [])

    useEffect(() => {
        let cancelled = false
        const csrf = refreshCsrf()
            .catch(() => undefined)

        api<Attempt>(assignmentApiPath + '/attempt')
            .then(async (data) => {
                if (cancelled) return
                applyAttempt(data)
                if (data.status === 'ResumePending') {
                    await csrf
                    if (cancelled || document.hidden) return
                    const resumed = await api<Attempt>(assignmentApiPath + '/begin', 'POST')
                    if (!cancelled) applyAttempt(resumed)
                }
            })
            .catch((problem: unknown) => {
                if (!cancelled && !(problem instanceof ApiError && problem.status === 404))
                    setError(message(problem))
            })
            .finally(() => {
                if (!cancelled) setLoading(false)
            })
        return () => {
            cancelled = true
        }
    }, [assignmentApiPath, applyAttempt])

    const status = attempt?.status
    const inProgress = status === 'InProgress'
    const timeExpired = attempt?.deadline != null && Date.parse(attempt.deadline) <= now + serverOffset
    const focusRound = attempt?.focusRound ?? 0
    useEffect(() => {
        if (!status) return
        const clock = inProgress ? window.setInterval(() => setNow(Date.now()), 1000) : undefined
        const sync = window.setInterval(
            async () => {
                if (requestInProgress.current) return
                const version = revision.current
                try {
                    const data = await api<Attempt>(assignmentApiPath + '/attempt')
                    if (revision.current === version) applyAttempt(data)
                } catch {}
            },
            inProgress ? 2500 : 5000,
        )
        return () => {
            clearInterval(clock)
            clearInterval(sync)
        }
    }, [status, inProgress, assignmentApiPath, applyAttempt])

    const report = useCallback(
        async (eventId: string, source?: FocusSource) => {
            try {
                revision.current++
                const data = await api<Attempt>(
                    assignmentApiPath + '/visibility',
                    'POST',
                    { eventId, round: focusRound, source },
                    true,
                )
                revision.current++
                applyAttempt(data)
                return true
            } catch (problem) {
                setError(message(problem))
                return false
            }
        },
        [assignmentApiPath, applyAttempt, focusRound],
    )
    useVisibilityGuard(inProgress && !timeExpired, id, focusRound, report)

    async function sendAttemptAction(path: string, data?: unknown) {
        if (requestInProgress.current) return
        requestInProgress.current = true
        const version = ++revision.current
        setBusy(true)
        setError('')
        try {
            const next = await api<Attempt>(assignmentApiPath + path, 'POST', data)
            if (revision.current === version || next.status !== 'InProgress') applyAttempt(next)
        } catch (problem) {
            setError(message(problem))
        } finally {
            requestInProgress.current = false
            setBusy(false)
        }
    }

    if (loading) return <p>Проверяем состояние работы…</p>
    if (!attempt)
        return (
            <section className="panel stack">
                <a className="back" href="#/">
                    ← Мои работы
                </a>
                <h1>Начать самостоятельную</h1>
                <p>
                    Общий таймер запустится сразу. До завершения работы не закрывайте вкладку и не
                    переключайтесь на другие вкладки или приложения. {focusRule}
                </p>
                <Notice text={error} error />
                <button disabled={busy} onClick={() => sendAttemptAction('/begin')}>
                    Начать работу
                </button>
            </section>
        )
    if (status === 'ResumePending')
        return (
            <section className="panel stack">
                <h1>Можно продолжить работу</h1>
                <p>Общий таймер запустится, когда вы продолжите. Сданные ответы сохранены.</p>
                <Notice text={error} error />
                <div>
                    <button disabled={busy} onClick={() => void sendAttemptAction('/begin')}>
                        Продолжить работу
                    </button>
                </div>
            </section>
        )
    if (!inProgress)
        return (
            <section className="panel stack">
                <h1>{attemptName[attempt.status]}</h1>
                <div className="actions">
                    <a className="button" href={`#/result/${id}`}>
                        Посмотреть результаты
                    </a>
                    <a href="#/">Мои работы</a>
                </div>
                <Notice text={error} error />
            </section>
        )

    const active = attempt.activeTask
    const secondsRemaining = (deadline: string) => (Date.parse(deadline) - now - serverOffset) / 1000
    function submit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        if (!active) return
        const answer = new FormData(event.currentTarget)
            .get('answer')

        void sendAttemptAction(`/tasks/${active.taskId}/answer/${active.difficulty}`, { answer })
    }
    return (
        <>
            <div className="section-head">
                <h1>Самостоятельная работа</h1>
                {attempt.deadline && (
                    <div className="timer">
                        Общее время <strong>{duration(secondsRemaining(attempt.deadline))}</strong>
                    </div>
                )}
            </div>
            <Notice text={error} error />
            <Notice
                text={`Не закрывайте вкладку с работой и не переключайтесь на другие вкладки или приложения. При закрытии вкладки таймер продолжит идти. ${focusRule}`}
            />
            {attempt.focusLossCount > 0 && <Notice text={`Потеря фокуса: ${attempt.focusLossCount} из 3.`} />}
            {timeExpired && (
                <Notice text="Общее время истекло. Завершите тестирование или попросите учителя возобновить попытку." />
            )}
            {active ? (
                <section className="panel active-task stack" key={`${active.taskId}:${active.difficulty}`}>
                    <div className="section-head">
                        <h2>
                            Задание {active.number} · {difficultyName[active.difficulty]}
                        </h2>
                        <div className="timer">
                            На задание <strong>{duration(secondsRemaining(active.deadline))}</strong>
                        </div>
                    </div>
                    {active.condition && <p className="condition">{active.condition}</p>}
                    {active.hasImage && (
                        <img
                            className="task-image"
                            src={`/api${assignmentApiPath}/tasks/${active.taskId}/image/${active.difficulty}`}
                            alt="Изображение условия"
                        />
                    )}
                    <form className="stack" onSubmit={submit}>
                        <label>
                            Ответ
                            <textarea
                                name="answer"
                                aria-describedby="answer-format"
                                required
                                maxLength={2000}
                                rows={3}
                            />
                        </label>
                        <p className="muted hint" id="answer-format">
                            Пишите ответ без кавычек. Регистр букв не важен.
                        </p>
                        <button disabled={busy || timeExpired || secondsRemaining(active.deadline) <= 0}>
                            Отправить ответ
                        </button>
                    </form>
                </section>
            ) : (
                <>
                    {!timeExpired &&
                        attempt.tasks.some((task) =>
                            task.options.some((option) => option.status === 'Available'),
                        ) && (
                            <p className="notice" id="start-task-warning">
                                <strong>Перед началом задания.</strong> Таймер запустится сразу после нажатия
                                «Начать». Пока это задание активно, другое открыть нельзя.
                                <br />
                                Пишите ответы без кавычек. Регистр букв не важен. Учитель перепроверит
                                итоговые баллы вручную.
                            </p>
                        )}
                    <div className="task-list">
                        {attempt.tasks.map((task) => (
                            <section className="task-section" key={task.id}>
                                <h2>
                                    {task.number}. {task.topic}
                                </h2>
                                {task.options.map((option) => (
                                    <div className="option-row" key={option.difficulty}>
                                        <div>
                                            <strong>{difficultyName[option.difficulty]}</strong>
                                            <small className="muted">
                                                {duration(option.timeLimit)} · {option.maxPoints} балл.
                                            </small>
                                        </div>
                                        {option.status === 'Available' ? (
                                            <button
                                                className="secondary"
                                                aria-describedby={
                                                    timeExpired ? undefined : 'start-task-warning'
                                                }
                                                disabled={busy || timeExpired}
                                                onClick={() =>
                                                    sendAttemptAction(`/tasks/${task.id}/begin`, {
                                                        difficulty: option.difficulty,
                                                    })
                                                }
                                            >
                                                Начать
                                            </button>
                                        ) : (
                                            <span className="muted">{optionName[option.status]}</span>
                                        )}
                                    </div>
                                ))}
                            </section>
                        ))}
                    </div>
                </>
            )}
            <div className="section-head">
                <button
                    className="secondary"
                    disabled={busy}
                    onClick={() => finishDialog.current?.showModal()}
                >
                    Завершить тестирование
                </button>
            </div>
            <dialog
                ref={finishDialog}
                className="finish-dialog"
                aria-labelledby="finish-title"
                aria-describedby="finish-description"
            >
                <h2 id="finish-title">Завершить тестирование?</h2>
                <p id="finish-description">
                    Отправленные ответы сохранятся. После завершения вернуться к заданиям самостоятельно
                    нельзя.
                </p>
                <div className="actions">
                    <button
                        type="button"
                        className="secondary"
                        autoFocus
                        onClick={() => finishDialog.current?.close()}
                    >
                        Продолжить работу
                    </button>
                    <button
                        type="button"
                        onClick={() => {
                            finishDialog.current?.close()
                            void sendAttemptAction('/finish')
                        }}
                    >
                        Завершить
                    </button>
                </div>
            </dialog>
        </>
    )
}

function StudentResult({ id }: { id: number }) {
    const assignmentApiPath = `${assignments}/${id}`
    const data = useData<Result>(assignmentApiPath + '/result')
    return (
        <>
            <a className="back" href="#/">
                ← Мои работы
            </a>
            <Notice text={data.error} error />
            {data.data && (
                <>
                    <Notice text="Учитель перепроверит итоговые баллы вручную." />
                    <ResultView
                        result={data.data}
                        showCorrectAnswers={false}
                        renderCondition={(task) => (
                            <>
                                {task.condition || (!task.hasImage && '—')}
                                {task.hasImage && (
                                    <a
                                        href={`/api${assignmentApiPath}/tasks/${task.taskId}/image/${task.difficulty}`}
                                        className="attachment"
                                        target="_blank"
                                        rel="noreferrer"
                                    >
                                        Изображение
                                    </a>
                                )}
                            </>
                        )}
                    />
                    <div className="section-head">
                        <a className="button" href={`#/puzzle/${id}`}>
                            К общему пазлу
                        </a>
                    </div>
                </>
            )}
        </>
    )
}

function PuzzlePage({ id }: { id: number }) {
    const assignmentApiPath = `${assignments}/${id}/puzzle`
    const [puzzle, setPuzzle] = useState<PuzzleState>()
    const [error, setError] = useState('')
    const [selected, setSelected] = useState(false)
    const [busy, setBusy] = useState(false)
    const revision = useRef(0)
    const occupied = useRef(false)

    useEffect(() => {
        let cancelled = false
        async function sync() {
            const version = revision.current
            if (occupied.current) return
            try {
                const data = await api<PuzzleState>(assignmentApiPath)
                if (!cancelled && revision.current === version) setPuzzle(data)
            } catch (problem) {
                if (!cancelled) setError(message(problem))
            }
        }
        void sync()
        const timer =
            puzzle?.status === 'Completed'
                ? undefined
                : window.setInterval(() => {
                      void sync()
                  }, 4000)
        return () => {
            cancelled = true
            clearInterval(timer)
        }
    }, [assignmentApiPath, puzzle?.status])

    async function place(slot: Slot) {
        if (!puzzle?.ownPiece || occupied.current) return
        occupied.current = true
        revision.current++
        setBusy(true)
        setError('')
        try {
            setPuzzle(
                await api<PuzzleState>(`${assignmentApiPath}/pieces/${puzzle.ownPiece.id}`, 'PUT', {
                    x: slot.x,
                    y: slot.y,
                }),
            )
            setSelected(false)
        } catch (problem) {
            setError(message(problem))
        } finally {
            occupied.current = false
            setBusy(false)
        }
    }

    const image = (piece: number) => `/api${assignmentApiPath}/pieces/${piece}/image`
    return (
        <>
            <a className="back" href={`#/result/${id}`}>
                ← Результаты
            </a>
            <h1>Общий пазл</h1>
            <Notice text={error} error />
            {!puzzle && !error && <p>Загрузка пазла…</p>}
            {puzzle && (
                <>
                    <div className="panel section-head">
                        <p>
                            {puzzle.status === 'Completed'
                                ? 'Пазл собран!'
                                : `Установлено ${puzzle.placed.length} из ${puzzle.participants}`}
                        </p>
                        <progress value={puzzle.placed.length} max={puzzle.participants} />
                    </div>
                    <div className="puzzle-area">
                        <PuzzleBoard
                            puzzle={puzzle}
                            image={image}
                            onPlace={place}
                            selected={selected}
                            busy={busy}
                        />
                        {puzzle.ownPiece && (
                            <section className="panel piece-panel">
                                <h2>Ваш фрагмент</h2>
                                <button
                                    className={selected ? 'piece selected' : 'piece'}
                                    aria-pressed={selected}
                                    onClick={() => setSelected(!selected)}
                                >
                                    <img
                                        alt="Ваш фрагмент пазла"
                                        draggable
                                        src={image(puzzle.ownPiece.id)}
                                        onDragStart={(event) =>
                                            event.dataTransfer.setData(
                                                'text/plain',
                                                String(puzzle.ownPiece?.id),
                                            )
                                        }
                                    />
                                </button>
                                {puzzle.status === 'Assembling' && (
                                    <p className="muted">
                                        Перетащите фрагмент или выберите его и нажмите на ячейку.
                                    </p>
                                )}
                            </section>
                        )}
                    </div>
                </>
            )}
        </>
    )
}
