import type { ReactNode } from 'react'
import { attemptName, difficultyName, type Result, type ResultTask } from '../types/school'

export function ResultView({
    result,
    renderCondition,
    renderActions,
    showCorrectAnswers = true,
}: {
    result: Result
    renderCondition?: (task: ResultTask) => ReactNode
    renderActions?: (task: ResultTask) => ReactNode
    showCorrectAnswers?: boolean
}) {
    return (
        <>
            <h1>{result.title}</h1>
            <p className="muted">{attemptName[result.status]}</p>
            <div className="stats">
                {[
                    ['Вариантов', result.total],
                    ['Верно', result.correct],
                    ['Неверно', result.incorrect],
                    ['Без ответа', result.unanswered],
                    ['Баллы', result.points],
                ].map(([label, count]) => (
                    <div key={label}>
                        <strong>{count}</strong>
                        <span>{label}</span>
                    </div>
                ))}
            </div>
            <div className="table-scroll">
                <table>
                    <thead>
                        <tr>
                            <th>Задание</th>
                            <th>Сложность</th>
                            {renderCondition && <th>Условие</th>}
                            <th>Ответ ученика</th>
                            {showCorrectAnswers && <th>Правильный ответ</th>}
                            <th>Баллы</th>
                            {renderActions && <th>Действия</th>}
                        </tr>
                    </thead>
                    <tbody>
                        {result.tasks.map((task) => (
                            <tr key={`${task.taskId}:${task.difficulty}`}>
                                <td>
                                    {task.number}. {task.topic}
                                </td>
                                <td>{difficultyName[task.difficulty]}</td>
                                {renderCondition && <td className="wrap">{renderCondition(task)}</td>}
                                <td className="wrap">{task.studentAnswer ?? '—'}</td>
                                {showCorrectAnswers && <td className="wrap">{task.correctAnswer ?? '—'}</td>}
                                <td>
                                    {task.points} / {task.maxPoints}
                                </td>
                                {renderActions && <td>{renderActions(task)}</td>}
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </>
    )
}
