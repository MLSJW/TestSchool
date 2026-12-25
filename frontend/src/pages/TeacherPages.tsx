import { useEffect, useState, type FormEvent } from 'react'
import { Empty, Notice, duration } from '../components/Feedback'
import { ResultView } from '../components/ResultView'
import { PasswordField } from '../components/PasswordField'
import { PuzzleBoard } from '../components/PuzzleBoard'
import { useAction } from '../hooks/useAction'
import { useData } from '../hooks/useData'
import { go } from '../hooks/usePath'
import { api } from '../services/api'
import {
    attemptName,
    difficulties,
    difficultyList,
    difficultyName,
    type Difficulty,
    type Student,
    type Topic,
    type BankItem,
    type PuzzleImage,
    type PuzzleState,
    type TestSummary,
    type TeacherAssignment,
    type Result,
    type ResultTask,
} from '../types/school'

const teacher = '/teacher'

export function TeacherPages({ path }: { path: string }) {
    const match = path.match(/^\/(publish|test-results|student-results|report|class-puzzle)\/(\d+)$/)
    if (match) {
        const [, page, id] = match
        if (page === 'publish') return <PublishPage key={path} id={Number(id)} />
        if (page === 'report') return <ReportPage key={path} id={Number(id)} />
        if (page === 'class-puzzle') return <ClassPuzzlePage key={path} id={Number(id)} />
        return <ResultsPage key={path} id={Number(id)} byStudent={page === 'student-results'} />
    }
    if (path === '/students') return <StudentsPage />
    if (path === '/bank') return <BankPage />
    if (path === '/images') return <ImagesPage />
    if (path === '/new') return <CreateTestPage />
    return <TestsPage />
}

function ActionStatus({ action }: { action: ReturnType<typeof useAction> }) {
    return (
        <>
            <Notice text={action.error} error />
            <Notice text={action.notice} />
        </>
    )
}

function StudentsPage() {
    const students = useData<Student[]>(teacher + '/students')
    const action = useAction()
    const importAction = useAction()
    const [importedCount, setImportedCount] = useState<number>()
    function create(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const values = Object.fromEntries(new FormData(form))
        void action.run(async () => {
            await api(teacher + '/students', 'POST', values)
            form.reset()
            await students.reload()
        }, 'Аккаунт ученика создан.')
    }
    function importStudents(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const values = new FormData(form)
        setImportedCount(undefined)
        void importAction.run(async () => {
            const { count } = await api<{ count: number }>(teacher + '/students/import', 'POST', values)
            setImportedCount(count)
            form.reset()
            await students.reload()
        })
    }
    return (
        <>
            <h1>Ученики</h1>
            <form className="panel" onSubmit={create}>
                <h2>Новый ученик</h2>
                <div className="form-grid">
                    <label>
                        Имя
                        <input name="firstName" required maxLength={100} />
                    </label>
                    <label>
                        Фамилия
                        <input name="lastName" required maxLength={100} />
                    </label>
                    <label>
                        Логин
                        <input name="login" autoComplete="off" required maxLength={256} />
                    </label>
                    <PasswordField autoComplete="new-password" />
                </div>
                <ActionStatus action={action} />
                <button disabled={action.busy}>Создать аккаунт</button>
            </form>
            <details className="panel">
                <summary>Импорт учеников из CSV</summary>
                <form className="stack" onSubmit={importStudents}>
                    <p className="muted hint">
                        CSV в UTF-8. Укажите имя, фамилию, логин и пароль для каждого ученика. До 100 учеников
                        и 2 МБ за раз. Файл содержит пароли, поэтому храните его в закрытом месте.
                    </p>
                    <a
                        download="schooltest-students.csv"
                        href={
                            'data:text/csv;charset=utf-8,' +
                            encodeURIComponent('\uFEFFFirstName;LastName;Login;Password\r\n')
                        }
                    >
                        Скачать шаблон CSV
                    </a>
                    <label>
                        CSV-файл
                        <input name="file" type="file" accept=".csv,text/csv" required />
                    </label>
                    <div>
                        <button disabled={importAction.busy}>Импортировать</button>
                    </div>
                    <ActionStatus action={importAction} />
                    {importedCount !== undefined && <Notice text={`Создано аккаунтов: ${importedCount}.`} />}
                </form>
            </details>
            <Notice text={students.error} error />
            <div className="table-scroll">
                <table>
                    <thead>
                        <tr>
                            <th>Ученик</th>
                            <th>Логин</th>
                            <th>Доступ</th>
                            <th>Управление</th>
                        </tr>
                    </thead>
                    <tbody>
                        {students.data?.map((student) => (
                            <StudentRow key={student.id} student={student} reload={students.reload} />
                        ))}
                    </tbody>
                </table>
            </div>
            {students.data?.length === 0 && <Empty>Учеников пока нет.</Empty>}
        </>
    )
}

function StudentRow({ student, reload }: { student: Student; reload: () => Promise<void> }) {
    const action = useAction()
    const url = `${teacher}/students/${student.id}`
    function deleteStudent() {
        if (
            !window.confirm(
                `Удалить ученика «${student.login}»? Вход будет закрыт. Если у ученика остался неустановленный фрагмент, класс может не закончить этот пазл.`,
            )
        )
            return
        void action.run(async () => {
            await api(url, 'DELETE')
            await reload()
        })
    }
    function update(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const data = new FormData(event.currentTarget)
        void action.run(async () => {
            await api(url, 'PUT', {
                firstName: data.get('firstName'),
                lastName: data.get('lastName'),
                isActive: data.has('isActive'),
            })
            await reload()
        }, 'Изменения сохранены.')
    }
    function password(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const values = Object.fromEntries(new FormData(form))
        void action.run(async () => {
            await api(url + '/password', 'PUT', values)
            form.reset()
        }, 'Пароль изменён.')
    }
    return (
        <tr>
            <td>
                {student.lastName} {student.firstName}
            </td>
            <td>{student.login}</td>
            <td>{student.isActive ? 'Активен' : 'Отключён'}</td>
            <td>
                <a href={`#/student-results/${student.id}`}>Результаты</a>
                <details>
                    <summary>Редактировать</summary>
                    <form className="stack" onSubmit={update}>
                        <label>
                            Имя
                            <input
                                name="firstName"
                                required
                                maxLength={100}
                                defaultValue={student.firstName}
                            />
                        </label>
                        <label>
                            Фамилия
                            <input name="lastName" required maxLength={100} defaultValue={student.lastName} />
                        </label>
                        <label className="check">
                            <input name="isActive" type="checkbox" defaultChecked={student.isActive} /> Вход
                            разрешён
                        </label>
                        <button disabled={action.busy}>Сохранить</button>
                    </form>
                    <form className="stack" onSubmit={password}>
                        <PasswordField label="Новый пароль" autoComplete="new-password" />
                        <button disabled={action.busy} className="secondary">
                            Сбросить пароль
                        </button>
                    </form>
                    <ActionStatus action={action} />
                    <button
                        type="button"
                        className="plain danger"
                        disabled={action.busy}
                        onClick={deleteStudent}
                    >
                        Удалить ученика
                    </button>
                </details>
            </td>
        </tr>
    )
}

function BankPage() {
    const topics = useData<Topic[]>(teacher + '/topics')
    const items = useData<BankItem[]>(teacher + '/bank')
    const topicAction = useAction()
    const itemAction = useAction()
    const importAction = useAction()
    const deleteAction = useAction()
    const [filter, setFilter] = useState('')
    const [edit, setEdit] = useState<Topic | null>(null)
    const visibleItems = items.data?.filter((item) => !filter || item.topicId === Number(filter)) ?? []
    function saveTopic(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const name = new FormData(form)
            .get('name')

        void topicAction.run(async () => {
            await api(teacher + '/topics' + (edit ? `/${edit.id}` : ''), edit ? 'PUT' : 'POST', { name })
            form.reset()
            setEdit(null)
            await topics.reload()
        }, 'Тема сохранена.')
    }
    function addItem(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const values = new FormData(form)
        void itemAction.run(async () => {
            const image = values.get('image')
            if (image instanceof File && image.size > 0) {
                await api(teacher + '/bank/with-image', 'POST', values)
            } else {
                values.delete('image')
                await api(teacher + '/bank', 'POST', {
                    ...Object.fromEntries(values),
                    topicId: Number(values.get('topicId')),
                })
            }
            form.reset()
            await items.reload()
        }, 'Задание добавлено.')
    }
    function importItems(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const values = new FormData(form)
        void importAction.run(async () => {
            await api(teacher + '/bank/import', 'POST', values)
            form.reset()
            setFilter(String(values.get('topicId')))
            await items.reload()
        }, 'Задания импортированы.')
    }
    function deleteItems(id?: number) {
        let path = teacher + '/bank'
        if (id !== undefined) path += `/${id}`
        else if (filter) path += `?topic=${filter}`
        const scope = filter ? 'выбранной темы' : 'всех тем'
        const message =
            id !== undefined ? 'Удалить задание из банка?' : `Удалить из банка все задания для ${scope}?`
        if (window.confirm(message))
            void deleteAction.run(
                async () => {
                    await api(path, 'DELETE')
                    await items.reload()
                },
                id !== undefined ? 'Задание удалено из банка.' : 'Задания удалены из банка.',
            )
    }
    return (
        <>
            <h1>Банк заданий</h1>
            <div className="columns">
                <section className="panel">
                    <h2>Темы</h2>
                    <form key={edit?.id ?? 0} className="stack" onSubmit={saveTopic}>
                        <label>
                            Название
                            <input name="name" required maxLength={150} defaultValue={edit?.name} />
                        </label>
                        <div className="actions">
                            <button disabled={topicAction.busy}>
                                {edit ? 'Сохранить' : 'Добавить тему'}
                            </button>
                            {edit && (
                                <button className="secondary" type="button" onClick={() => setEdit(null)}>
                                    Отмена
                                </button>
                            )}
                        </div>
                    </form>
                    <Notice text={topics.error} error />
                    <ActionStatus action={topicAction} />
                    <ul className="rows">
                        {topics.data?.map((topic) => (
                            <li key={topic.id}>
                                <span>{topic.name}</span>
                                <div className="actions">
                                    <button className="plain" onClick={() => setEdit(topic)}>
                                        Изменить
                                    </button>
                                    <button
                                        className="plain danger"
                                        disabled={topicAction.busy}
                                        onClick={() => {
                                            if (window.confirm(`Удалить тему «${topic.name}»?`))
                                                void topicAction.run(async () => {
                                                    await api(`${teacher}/topics/${topic.id}`, 'DELETE')
                                                    if (edit?.id === topic.id) setEdit(null)
                                                    if (filter === String(topic.id)) setFilter('')
                                                    await topics.reload()
                                                }, 'Тема удалена.')
                                        }}
                                    >
                                        Удалить
                                    </button>
                                </div>
                            </li>
                        ))}
                    </ul>
                </section>
                <form className="panel stack" onSubmit={addItem}>
                    <h2>Новое задание</h2>
                    <label>
                        Тема
                        <select name="topicId" required defaultValue="">
                            <option value="" disabled>
                                Выберите тему
                            </option>
                            {topics.data?.map((topic) => (
                                <option key={topic.id} value={topic.id}>
                                    {topic.name}
                                </option>
                            ))}
                        </select>
                    </label>
                    <label>
                        Сложность
                        <select name="difficulty">
                            {difficulties.map((level) => (
                                <option key={level} value={level}>
                                    {difficultyName[level]}
                                </option>
                            ))}
                        </select>
                    </label>
                    <label>
                        Условие
                        <textarea name="condition" maxLength={8000} rows={4} />
                    </label>
                    <label>
                        Изображение условия
                        <input type="file" name="image" accept="image/png,image/jpeg,image/webp" />
                    </label>
                    <p className="muted hint">
                        Введите текст, прикрепите изображение до 8 МБ или добавьте оба.
                    </p>
                    <label>
                        Правильный ответ
                        <textarea name="correctAnswer" required maxLength={2000} rows={2} />
                    </label>
                    <ActionStatus action={itemAction} />
                    <button disabled={itemAction.busy}>Добавить задание</button>
                </form>
            </div>
            <details className="panel">
                <summary>Импорт из CSV</summary>
                <form className="stack" onSubmit={importItems}>
                    <p className="muted hint">
                        CSV в UTF-8. Первая строка — Difficulty;Condition;CorrectAnswer. Уровни — Easy,
                        Medium, Hard. До 2 МБ и 2000 текстовых заданий.
                    </p>
                    <a
                        download="schooltest-bank.csv"
                        href={
                            'data:text/csv;charset=utf-8,' +
                            encodeURIComponent(
                                '\uFEFFDifficulty;Condition;CorrectAnswer\r\nEasy;Сколько будет 2 + 2?;4\r\n',
                            )
                        }
                    >
                        Скачать пример CSV
                    </a>
                    <label>
                        Тема
                        <select name="topicId" required defaultValue="">
                            <option value="" disabled>
                                Выберите тему
                            </option>
                            {topics.data?.map((topic) => (
                                <option key={topic.id} value={topic.id}>
                                    {topic.name}
                                </option>
                            ))}
                        </select>
                    </label>
                    <label>
                        CSV-файл
                        <input name="file" type="file" accept=".csv,text/csv" required />
                    </label>
                    <div>
                        <button disabled={importAction.busy}>Импортировать</button>
                    </div>
                    <ActionStatus action={importAction} />
                </form>
            </details>
            <div className="section-head">
                <h2>Задания</h2>
                <label>
                    Показать тему
                    <select value={filter} onChange={(event) => setFilter(event.target.value)}>
                        <option value="">Все темы</option>
                        {topics.data?.map((topic) => (
                            <option key={topic.id} value={topic.id}>
                                {topic.name}
                            </option>
                        ))}
                    </select>
                </label>
            </div>
            <div className="actions">
                <button
                    className="plain danger"
                    disabled={deleteAction.busy || visibleItems.length === 0}
                    onClick={() => deleteItems()}
                >
                    {filter ? 'Удалить задания темы' : 'Очистить банк'}
                </button>
            </div>
            <ActionStatus action={deleteAction} />
            <Notice text={items.error} error />
            <div className="table-scroll">
                <table>
                    <thead>
                        <tr>
                            <th>Тема</th>
                            <th>Уровень</th>
                            <th>Условие</th>
                            <th>Ответ</th>
                            <th>Действия</th>
                        </tr>
                    </thead>
                    <tbody>
                        {visibleItems.map((item) => (
                            <tr key={item.id}>
                                <td>{topics.data?.find((topic) => topic.id === item.topicId)?.name}</td>
                                <td>{difficultyName[item.difficulty]}</td>
                                <td className="wrap">
                                    {item.condition}
                                    {item.hasImage && (
                                        <a
                                            className="attachment"
                                            href={`/api/teacher/bank/${item.id}/image`}
                                            target="_blank"
                                            rel="noreferrer"
                                        >
                                            Изображение
                                        </a>
                                    )}
                                </td>
                                <td className="wrap">{item.correctAnswer}</td>
                                <td>
                                    <button
                                        className="plain danger"
                                        disabled={deleteAction.busy}
                                        onClick={() => deleteItems(item.id)}
                                    >
                                        Удалить
                                    </button>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </>
    )
}

function ImagesPage() {
    const images = useData<PuzzleImage[]>(teacher + '/images')
    const action = useAction()
    function upload(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const form = event.currentTarget
        const data = new FormData(form)
        void action.run(async () => {
            await api(teacher + '/images', 'POST', data)
            form.reset()
            await images.reload()
        }, 'Изображение загружено.')
    }
    return (
        <>
            <h1>Изображения для пазлов</h1>
            <form className="panel stack" onSubmit={upload}>
                <label>
                    Название
                    <input name="name" maxLength={150} required />
                </label>
                <label>
                    Целое изображение
                    <input type="file" name="file" accept="image/png,image/jpeg,image/webp" required />
                </label>
                <p className="muted">JPEG, PNG или WebP до 8 МБ.</p>
                <ActionStatus action={action} />
                <button disabled={action.busy}>Загрузить</button>
            </form>
            <Notice text={images.error} error />
            <ul className="rows">
                {images.data?.map((image) => (
                    <li key={image.id}>{image.name}</li>
                ))}
            </ul>
            {images.data?.length === 0 && <Empty>Изображений пока нет.</Empty>}
        </>
    )
}

function TestsPage() {
    const tests = useData<TestSummary[]>(teacher + '/tests')
    const action = useAction()
    function deleteTest(test: TestSummary) {
        const message = test.published
            ? `Удалить работу «${test.title}»? Ученики потеряют доступ к работе, результатам и её пазлу.`
            : `Удалить черновик «${test.title}»?`
        if (!window.confirm(message)) return
        void action.run(async () => {
            await api(`${teacher}/tests/${test.id}`, 'DELETE')
            await tests.reload()
        }, 'Работа удалена.')
    }
    return (
        <>
            <div className="section-head">
                <h1>Самостоятельные работы</h1>
                <a className="button" href="#/new">
                    Новая работа
                </a>
            </div>
            <Notice text={tests.error} error />
            <ActionStatus action={action} />
            {tests.data?.length === 0 && (
                <Empty>Работ пока нет. Создайте первую, когда темы, задания и изображение готовы.</Empty>
            )}
            <div className="work-list">
                {tests.data?.map((test) => (
                    <article key={test.id} className="work-row">
                        <div>
                            <h2>{test.title}</h2>
                            <p className="muted">
                                {test.published ? 'Назначена' : 'Черновик'} · {duration(test.totalTimeLimit)}{' '}
                                · Участников {test.participantCount}
                            </p>
                        </div>
                        <div className="actions">
                            <a href={test.published ? `#/test-results/${test.id}` : `#/publish/${test.id}`}>
                                {test.published ? 'Результаты' : 'Назначить ученикам'}
                            </a>
                            <button
                                className="plain danger"
                                disabled={action.busy}
                                onClick={() => deleteTest(test)}
                            >
                                Удалить
                            </button>
                        </div>
                    </article>
                ))}
            </div>
        </>
    )
}

function CreateTestPage() {
    const topics = useData<Topic[]>(teacher + '/topics')
    const images = useData<PuzzleImage[]>(teacher + '/images')
    const [rows, setRows] = useState([1])
    const [nextRow, setNextRow] = useState(2)
    const action = useAction()
    function create(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const data = new FormData(event.currentTarget)
        const tasks = rows.map((row) => {
            const field = (name: string) => Number(data.get(`${row}-${name}`))
            return {
                topicId: field('topic'),
                easyTimeLimit: field('EasyTime') * 60,
                mediumTimeLimit: field('MediumTime') * 60,
                hardTimeLimit: field('HardTime') * 60,
                easyPoints: field('EasyPoints'),
                mediumPoints: field('MediumPoints'),
                hardPoints: field('HardPoints'),
            }
        })
        void action.run(async () => {
            const result = await api<TestSummary>(teacher + '/tests', 'POST', {
                title: data.get('title'),
                totalTimeLimit: Number(data.get('time')) * 60,
                participantCount: Number(data.get('count')),
                puzzleId: Number(data.get('image')),
                tasks,
            })
            go(`/publish/${result.id}`)
        })
    }
    return (
        <>
            <a className="back" href="#/">
                ← Работы
            </a>
            <h1>Новая самостоятельная</h1>
            <Notice text={topics.error || images.error} error />
            {topics.data?.length === 0 && <Notice text="Сначала добавьте тему в банке заданий." />}
            {images.data?.length === 0 && <Notice text="Сначала загрузите изображение для пазла." />}
            <form className="stack" onSubmit={create}>
                <div className="panel form-grid">
                    <label>
                        Название
                        <input name="title" required maxLength={200} />
                    </label>
                    <label>
                        Общее время, минуты
                        <input name="time" type="number" min={1} max={240} defaultValue={45} required />
                    </label>
                    <label>
                        Число участников
                        <input name="count" type="number" min={1} max={100} defaultValue={14} required />
                    </label>
                    <label>
                        Изображение
                        <select name="image" required defaultValue="">
                            <option value="" disabled>
                                Выберите изображение
                            </option>
                            {images.data?.map((image) => (
                                <option value={image.id} key={image.id}>
                                    {image.name}
                                </option>
                            ))}
                        </select>
                    </label>
                </div>
                {rows.map((row, index) => (
                    <fieldset className="panel stack" key={row}>
                        <legend>Задание {index + 1}</legend>
                        <label>
                            Тема
                            <select name={`${row}-topic`} required defaultValue="">
                                <option value="" disabled>
                                    Выберите тему
                                </option>
                                {topics.data?.map((topic) => (
                                    <option value={topic.id} key={topic.id}>
                                        {topic.name}
                                    </option>
                                ))}
                            </select>
                        </label>
                        <div className="level-grid">
                            {difficulties.map((level, index) => (
                                <div className="group" key={level}>
                                    <h3>{difficultyName[level]}</h3>
                                    <label>
                                        Время, минуты
                                        <input
                                            name={`${row}-${level}Time`}
                                            type="number"
                                            min={1}
                                            max={240}
                                            defaultValue={[3, 5, 8][index]}
                                            required
                                        />
                                    </label>
                                    <label>
                                        Баллы
                                        <input
                                            name={`${row}-${level}Points`}
                                            type="number"
                                            min={0}
                                            max={10000}
                                            defaultValue={index + 1}
                                            required
                                        />
                                    </label>
                                </div>
                            ))}
                        </div>
                        {rows.length > 1 && (
                            <button
                                type="button"
                                className="plain danger"
                                onClick={() => setRows(rows.filter((id) => id !== row))}
                            >
                                Убрать задание
                            </button>
                        )}
                    </fieldset>
                ))}
                <ActionStatus action={action} />
                <div className="actions">
                    <button
                        type="button"
                        className="secondary"
                        disabled={rows.length >= 100}
                        onClick={() => {
                            setRows([...rows, nextRow])
                            setNextRow(nextRow + 1)
                        }}
                    >
                        Добавить задание
                    </button>
                    <button disabled={action.busy || !topics.data?.length || !images.data?.length}>
                        Создать работу
                    </button>
                </div>
            </form>
        </>
    )
}

function PublishPage({ id }: { id: number }) {
    const tests = useData<TestSummary[]>(teacher + '/tests')
    const students = useData<Student[]>(teacher + '/students')
    const test = tests.data?.find((test) => test.id === id)
    const [chosen, setChosen] = useState<Record<number, Difficulty[]>>({})
    const action = useAction()
    const count = Object.keys(chosen).length
    function publish(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        void action.run(async () => {
            await api(`${teacher}/tests/${id}/publish`, 'POST', {
                assignments: Object.entries(chosen)
                    .map(([studentId, levels]) => ({
                        studentId: Number(studentId),
                        allowedDifficulties: levels,
                    })),
            })
            go(`/test-results/${id}`)
        })
    }
    function chooseStudent(studentId: number, checked: boolean) {
        const next = { ...chosen }
        if (checked) next[studentId] = [...difficulties]
        else delete next[studentId]
        setChosen(next)
    }
    function chooseLevel(studentId: number, level: Difficulty, checked: boolean) {
        const levels = chosen[studentId]
        if (!levels) return
        setChosen({
            ...chosen,
            [studentId]: checked ? [...levels, level] : levels.filter((item) => item !== level),
        })
    }
    return (
        <>
            <a className="back" href="#/">
                ← Работы
            </a>
            <h1>Назначить работу</h1>
            <Notice text={tests.error || students.error} error />
            {test && (
                <>
                    <p className="muted">
                        {test.title} · Выбрано {count} из {test.participantCount}
                    </p>
                    {test.published ? (
                        <a href={`#/test-results/${id}`}>Открыть результаты</a>
                    ) : (
                        <form className="stack" onSubmit={publish}>
                            <div className="table-scroll assignment-scroll">
                                <table className="assignment-table">
                                    <thead>
                                        <tr>
                                            <th>Ученик</th>
                                            {difficulties.map((level) => (
                                                <th key={level}>{difficultyName[level]}</th>
                                            ))}
                                        </tr>
                                    </thead>
                                    <tbody>
                                        {students.data
                                            ?.filter((student) => student.isActive)
                                            .map((student) => (
                                                <tr key={student.id}>
                                                    <td>
                                                        <label className="check">
                                                            <input
                                                                type="checkbox"
                                                                checked={chosen[student.id] !== undefined}
                                                                onChange={(event) =>
                                                                    chooseStudent(
                                                                        student.id,
                                                                        event.target.checked,
                                                                    )
                                                                }
                                                            />
                                                            {student.lastName} {student.firstName}
                                                        </label>
                                                    </td>
                                                    {difficulties.map((level) => (
                                                        <td key={level}>
                                                            <input
                                                                type="checkbox"
                                                                aria-label={`${student.login}: ${difficultyName[level]}`}
                                                                disabled={chosen[student.id] === undefined}
                                                                checked={
                                                                    chosen[student.id]?.includes(level) ??
                                                                    false
                                                                }
                                                                onChange={(event) =>
                                                                    chooseLevel(
                                                                        student.id,
                                                                        level,
                                                                        event.target.checked,
                                                                    )
                                                                }
                                                            />
                                                        </td>
                                                    ))}
                                                </tr>
                                            ))}
                                    </tbody>
                                </table>
                            </div>
                            <ActionStatus action={action} />
                            <button
                                disabled={
                                    count !== test.participantCount ||
                                    Object.values(chosen)
                                        .some((levels) => levels.length === 0) ||
                                    action.busy
                                }
                            >
                                Назначить работу
                            </button>
                        </form>
                    )}
                </>
            )}
        </>
    )
}

function ResultsPage({ id, byStudent }: { id: number; byStudent: boolean }) {
    const data = useData<TeacherAssignment[]>(`${teacher}/${byStudent ? 'students' : 'tests'}/${id}/results`)
    const action = useAction()
    function resume(assignmentId: number) {
        if (
            !window.confirm(
                'Разрешить продолжить попытку? Таймер запустится, когда ученик откроет работу. Сданные ответы сохранятся.',
            )
        )
            return
        void action.run(async () => {
            await api(`${teacher}/assignments/${assignmentId}/resume`, 'POST')
            await data.reload()
        }, 'Ученику разрешено продолжить. Таймер пока не запущен.')
    }
    return (
        <>
            <a className="back" href={byStudent ? '#/students' : '#/'}>
                ← Назад
            </a>
            <div className="section-head">
                <h1>Результаты</h1>
                <div className="actions">
                    {!byStudent && !!data.data?.length && (
                        <a className="button" href={`#/class-puzzle/${id}`}>
                            Пазл класса
                        </a>
                    )}
                    <button className="secondary" onClick={data.reload}>
                        Обновить
                    </button>
                </div>
            </div>
            <Notice text={data.error} error />
            <ActionStatus action={action} />
            <div className="table-scroll">
                <table>
                    <thead>
                        <tr>
                            <th>{byStudent ? 'Работа' : 'Ученик'}</th>
                            <th>Сложность</th>
                            <th>Статус</th>
                            <th>Баллы</th>
                            <th>Отчёт</th>
                        </tr>
                    </thead>
                    <tbody>
                        {data.data?.map((row) => (
                            <tr key={row.assignmentId}>
                                <td>{byStudent ? row.title : row.name}</td>
                                <td>{difficultyList(row.allowedDifficulties)}</td>
                                <td>{row.status ? attemptName[row.status] : 'Не начата'}</td>
                                <td>{row.points}</td>
                                <td>
                                    <div className="actions">
                                        {row.status && <a href={`#/report/${row.assignmentId}`}>Подробнее</a>}
                                        {row.status && row.status !== 'ResumePending' && (
                                            <button
                                                className="plain"
                                                disabled={action.busy}
                                                onClick={() => resume(row.assignmentId)}
                                            >
                                                Возобновить
                                            </button>
                                        )}
                                    </div>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {data.data?.length === 0 && <Empty>Назначений пока нет.</Empty>}
        </>
    )
}

function ClassPuzzlePage({ id }: { id: number }) {
    const endpoint = `${teacher}/tests/${id}/puzzle`
    const { data, error, reload } = useData<{ title: string; puzzle: PuzzleState }>(endpoint)
    const completed = data?.puzzle.status === 'Completed'
    useEffect(() => {
        if (completed) return
        const timer = window.setInterval(() => {
            void reload()
        }, 5000)
        return () => clearInterval(timer)
    }, [completed, reload])
    return (
        <>
            <a className="back" href={`#/test-results/${id}`}>
                ← К результатам
            </a>
            <h1>Пазл класса</h1>
            <Notice text={error} error />
            {data && (
                <>
                    <p className="muted">{data.title}</p>
                    <div className="panel section-head">
                        <p>
                            {completed
                                ? 'Пазл собран!'
                                : `Установлено ${data.puzzle.placed.length} из ${data.puzzle.participants}`}
                        </p>
                        <progress
                            aria-label="Прогресс сборки"
                            value={data.puzzle.placed.length}
                            max={data.puzzle.participants}
                        />
                    </div>
                    <div className="puzzle-area">
                        <PuzzleBoard
                            puzzle={data.puzzle}
                            image={(piece) => `/api${endpoint}/pieces/${piece}/image`}
                        />
                    </div>
                </>
            )}
            {!data && !error && <p>Загрузка пазла…</p>}
        </>
    )
}

function ReportPage({ id }: { id: number }) {
    const endpoint = `${teacher}/assignments/${id}`
    const data = useData<Result>(endpoint + '/result')
    const action = useAction()
    function addPoint(task: ResultTask) {
        if (
            !window.confirm(
                `Добавить 1 балл за задание №${task.number} (${difficultyName[task.difficulty]})? Будет ${task.points + 1} из ${task.maxPoints}.`,
            )
        )
            return
        void action.run(async () => {
            await api(`${endpoint}/tasks/${task.taskId}/points/${task.difficulty}`, 'PUT', {
                points: task.points + 1,
            })
            await data.reload()
        }, 'Добавлен 1 балл.')
    }
    const canAddPoint = (task: ResultTask) => task.studentAnswer !== null && task.points < task.maxPoints
    return (
        <>
            <button className="plain back" onClick={() => history.back()}>
                ← К результатам
            </button>
            <Notice text={data.error} error />
            <ActionStatus action={action} />
            {data.data && (
                <ResultView
                    result={data.data}
                    renderCondition={(task) => (
                        <>
                            {task.condition}
                            {task.hasImage && (
                                <a
                                    className="attachment"
                                    target="_blank"
                                    rel="noreferrer"
                                    href={`/api/teacher/assignments/${id}/tasks/${task.taskId}/image/${task.difficulty}`}
                                >
                                    Изображение
                                </a>
                            )}
                        </>
                    )}
                    renderActions={
                        data.data.tasks.some(canAddPoint)
                            ? (task) =>
                                  canAddPoint(task) && (
                                      <button
                                          type="button"
                                          className="plain"
                                          disabled={action.busy}
                                          onClick={() => addPoint(task)}
                                      >
                                          +1 балл
                                      </button>
                                  )
                            : undefined
                    }
                />
            )}
        </>
    )
}
