export type Difficulty = 'Easy' | 'Medium' | 'Hard'
export const difficulties: Difficulty[] = ['Easy', 'Medium', 'Hard']
export const difficultyName: Record<Difficulty, string> = {
    Easy: 'Лёгкий',
    Medium: 'Средний',
    Hard: 'Сложный',
}
export function difficultyList(levels: Difficulty[]) {
    return levels.length === 3
        ? 'Все уровни'
        : levels
            .map((level) => difficultyName[level])
            .join(', ')
}

export type AttemptStatus = 'InProgress' | 'Completed' | 'TimeExpired' | 'Locked' | 'ResumePending'
export const attemptName: Record<AttemptStatus, string> = {
    InProgress: 'В процессе',
    Completed: 'Завершена',
    TimeExpired: 'Время истекло',
    Locked: 'Завершена после потери фокуса',
    ResumePending: 'Ожидает продолжения',
}
export type OptionStatus = 'Available' | 'Active' | 'Completed' | 'TimeExpired' | 'Locked'
export const optionName: Record<OptionStatus, string> = {
    Available: 'Доступно',
    Active: 'Решается',
    Completed: 'Ответ сохранён',
    TimeExpired: 'Время истекло',
    Locked: 'Закрыто',
}

export interface Session {
    login: string
    role: 'Teacher' | 'Student'
}
export interface Student {
    id: number
    login: string
    firstName: string
    lastName: string
    isActive: boolean
}
export interface Topic {
    id: number
    name: string
}
export interface BankItem {
    id: number
    topicId: number
    difficulty: Difficulty
    condition: string
    correctAnswer: string
    hasImage: boolean
}
export interface PuzzleImage {
    id: number
    name: string
}
export interface TestSummary {
    id: number
    title: string
    totalTimeLimit: number
    participantCount: number
    published: boolean
}
export interface TeacherAssignment {
    assignmentId: number
    studentId: number
    name: string
    title: string
    allowedDifficulties: Difficulty[]
    status: AttemptStatus | null
    points: number
}
export interface Assignment {
    assignmentId: number
    title: string
    allowedDifficulties: Difficulty[]
    status: AttemptStatus | null
}
export interface Option {
    difficulty: Difficulty
    status: OptionStatus
    timeLimit: number
    maxPoints: number
    studentAnswer: string | null
}
export interface TestTask {
    id: number
    number: number
    topic: string
    options: Option[]
}
export interface ActiveTask {
    taskId: number
    number: number
    difficulty: Difficulty
    condition: string
    hasImage: boolean
    deadline: string
}
export interface Attempt {
    status: AttemptStatus
    deadline: string | null
    serverTime: string
    focusRound: number
    focusLossCount: number
    tasks: TestTask[]
    activeTask: ActiveTask | null
}
export interface ResultTask {
    taskId: number
    number: number
    topic: string
    difficulty: Difficulty
    studentAnswer: string | null
    correctAnswer: string | null
    isCorrect: boolean | null
    points: number
    maxPoints: number
    hasImage: boolean
    condition: string | null
}
export interface Result {
    title: string
    status: AttemptStatus
    total: number
    correct: number
    incorrect: number
    unanswered: number
    points: number
    serverTime: string
    tasks: ResultTask[]
}
export interface Slot {
    x: number
    y: number
    width: number
    height: number
}
export interface PlacedPiece extends Slot {
    id: number
}
export interface PuzzleState {
    status: 'Assembling' | 'Completed'
    awarded: number
    participants: number
    width: number
    height: number
    slots: Slot[]
    placed: PlacedPiece[]
    ownPiece: { id: number; width: number; height: number } | null
}
