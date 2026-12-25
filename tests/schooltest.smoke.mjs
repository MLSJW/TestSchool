import assert from 'node:assert/strict'
import { randomUUID } from 'node:crypto'
import { deflateSync, crc32 } from 'node:zlib'
import { setTimeout as wait } from 'node:timers/promises'
import { execFileSync } from 'node:child_process'

const base = process.env.SCHOOLTEST_API ?? 'http://127.0.0.1:5000'
const teacherLogin = process.env.SCHOOLTEST_TEACHER
const teacherPassword = process.env.SCHOOLTEST_PASSWORD
assert(
    teacherLogin && teacherPassword,
    'Set SCHOOLTEST_TEACHER and SCHOOLTEST_PASSWORD for a disposable database.',
)
const suffix = randomUUID()
    .slice(0, 8)
const password = 'Aa1!' + randomUUID()

class Client {
    cookies = new Map()
    token = ''

    async request(path, { method = 'GET', body, status = 200, csrf = true } = {}) {
        const headers = {}
        if (this.cookies.size)
            headers.cookie = [...this.cookies]
                .map(([key, value]) => key + '=' + value)
                .join('; ')
        let payload = body
        if (body && !(body instanceof FormData)) {
            headers['content-type'] = 'application/json'
            payload = JSON.stringify(body)
        }
        if (csrf && method !== 'GET' && this.token) headers['x-csrf-token'] = this.token
        const response = await fetch(base + '/api' + path, { method, headers, body: payload })
        for (const cookie of response.headers.getSetCookie()) {
            const pair = cookie.split(';')[0]
            const delimiter = pair.indexOf('=')
            this.cookies.set(pair.slice(0, delimiter), pair.slice(delimiter + 1))
        }
        const kind = response.headers.get('content-type') ?? ''
        const result = kind.includes('image/png')
            ? Buffer.from(await response.arrayBuffer())
            : kind.includes('json')
              ? await response.json()
              : await response.text()
        const expected = Array.isArray(status) ? status : [status]
        assert(
            expected.includes(response.status),
            method + ' ' + path + ' → ' + response.status + ' ' + JSON.stringify(result)
                .slice(0, 400),
        )
        return result
    }

    get(path, status) {
        return this.request(path, { status })
    }
    post(path, body, status) {
        return this.request(path, { method: 'POST', body, status })
    }
    put(path, body, status) {
        return this.request(path, { method: 'PUT', body, status })
    }

    async login(login, password, status = 200) {
        this.token = (await this.get('/auth/csrf')).token
        const session = await this.post('/auth/login', { login, password }, status)
        if (status === 200) this.token = (await this.get('/auth/csrf')).token
        return session
    }
}

function sameTime(left, right) {
    assert.equal(Date.parse(left), Date.parse(right))
}

function png(width, height) {
    function chunk(name, data) {
        const type = Buffer.from(name)
        const length = Buffer.alloc(4)
        length.writeUInt32BE(data.length)
        const crc = Buffer.alloc(4)
        crc.writeUInt32BE(crc32(Buffer.concat([type, data])))
        return Buffer.concat([length, type, data, crc])
    }

    const header = Buffer.alloc(13)
    header.writeUInt32BE(width, 0)
    header.writeUInt32BE(height, 4)
    header[8] = 8
    header[9] = 2
    const pixels = Buffer.alloc((1 + width * 3) * height)
    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            const offset = y * (1 + width * 3) + 1 + x * 3
            pixels[offset] = x * 2
            pixels[offset + 1] = y * 2
            pixels[offset + 2] = 130
        }
    }
    return Buffer.concat([
        Buffer.from('89504e470d0a1a0a', 'hex'),
        chunk('IHDR', header),
        chunk('IDAT', deflateSync(pixels)),
        chunk('IEND', Buffer.alloc(0)),
    ])
}

const teacher = new Client()
assert.equal((await teacher.login(teacherLogin, teacherPassword)).role, 'Teacher')
const students = []
const levelSets = [['Easy'], ['Medium', 'Hard'], ['Hard'], ['Easy', 'Medium', 'Hard'], ['Easy', 'Medium']]
for (const [index, levels] of levelSets.entries()) {
    const login = 'fixture-' + suffix + '-' + index
    const account = await teacher.post(
        '/teacher/students',
        { login, password, firstName: 'Ученик', lastName: String(index) },
        201,
    )
    const client = new Client()
    assert.equal((await client.login(login, password)).role, 'Student')
    students.push({ client, account, levels })
}
await students[0].client.get('/teacher/students', 403)
await new Client()
    .get('/student/assignments', 401)
await teacher.request('/teacher/topics', {
    method: 'POST',
    csrf: false,
    body: { name: 'CSRF check' },
    status: 400,
})
const topic = await teacher.post('/teacher/topics', { name: 'Уравнения ' + suffix })
await teacher.put('/teacher/topics/' + topic.id, { name: 'Линейные уравнения ' + suffix })
const unused = await teacher.post('/teacher/topics', { name: 'Unused ' + suffix })
await teacher.request('/teacher/topics/' + unused.id, { method: 'DELETE', status: 204 })

const upload = new FormData()
upload.append('name', 'Пазл ' + suffix)
upload.append('file', new Blob([png(101, 103)], { type: 'image/png' }), 'fixture.png')
const image = await teacher.post('/teacher/images', upload)
const task = {
    topicId: topic.id,
    easyTimeLimit: 2,
    mediumTimeLimit: 20,
    hardTimeLimit: 20,
    easyPoints: 1,
    mediumPoints: 2,
    hardPoints: 3,
}
const config = {
    title: 'Самостоятельная ' + suffix,
    totalTimeLimit: 180,
    participantCount: students.length,
    puzzleId: image.id,
    tasks: [task, { ...task, easyTimeLimit: 20 }],
}
const work = await teacher.post('/teacher/tests', config)
const publishPath = '/teacher/tests/' + work.id + '/publish'
const roster = {
    assignments: students.map((x) => ({ studentId: x.account.id, allowedDifficulties: x.levels })),
}
await teacher.post(publishPath, { assignments: roster.assignments.slice(1) }, 400)
await teacher.post(
    publishPath,
    {
        assignments: [{ ...roster.assignments[0], allowedDifficulties: [] }, ...roster.assignments.slice(1)],
    },
    400,
)
await teacher.post(publishPath, roster, 400)
for (const level of ['Easy', 'Medium', 'Hard']) {
    for (let i = 0; i < 4; i++) {
        await teacher.post('/teacher/bank', {
            topicId: topic.id,
            difficulty: level,
            condition: 'Вариант ' + level + ' ' + i,
            correctAnswer: 'ДА   ответ',
        })
    }
}
await teacher.request('/teacher/topics/' + topic.id, { method: 'DELETE', status: 409 })
await teacher.post(publishPath, roster, 204)
await teacher.post(publishPath, roster, 409)

const reports = await teacher.get('/teacher/tests/' + work.id + '/results')
assert.equal(reports.length, 5)
assert(reports.every((row) => row.status === null && row.points === 0))
for (const student of students) {
    const [assignment] = await student.client.get('/student/assignments')
    assert.deepEqual(assignment.allowedDifficulties, student.levels)
    student.id = assignment.assignmentId
    student.path = '/student/assignments/' + student.id
}
await students[0].client.get(students[1].path + '/attempt', 404)
await students[0].client.post(students[1].path + '/begin', undefined, 404)
const [easy, medium, hard, any, secondEasy] = students

function taskRoute(student, task, action) {
    return student.path + '/tasks/' + task.id + '/' + action
}
function start(client, student, task, difficulty, status) {
    return client.post(taskRoute(student, task, 'begin'), { difficulty }, status)
}
function submit(student, task, level, answer = 'да   ОТВЕТ') {
    return student.client.post(taskRoute(student, task, 'answer/' + level), { answer })
}

const openTwice = await Promise.all([
    easy.client.post(easy.path + '/begin'),
    easy.client.post(easy.path + '/begin'),
])
sameTime(openTwice[0].deadline, openTwice[1].deadline)
assert.deepEqual(openTwice[0].tasks, openTwice[1].tasks)
const first = openTwice[0]
assert(first.tasks.every((x) => x.options.length === 1 && x.options[0].difficulty === 'Easy'))
assert.equal(first.activeTask, null)
assert(
    !JSON.stringify(first)
        .includes('Вариант')
)
assert(
    !JSON.stringify(first)
        .includes('ответ')
)
await start(easy.client, easy, first.tasks[0], 'Hard', 404)
const active = await start(easy.client, easy, first.tasks[0], 'Easy')
assert(active.activeTask.condition.startsWith('Вариант Easy'))
assert(Date.parse(active.activeTask.deadline) < Date.parse(active.deadline))
const resumed = (await easy.client.get(easy.path + '/attempt')).activeTask
assert.equal(resumed.condition, active.activeTask.condition)
sameTime(resumed.deadline, active.activeTask.deadline)
await start(easy.client, easy, first.tasks[1], 'Easy', 409)
await wait(2200)
const next = await start(easy.client, easy, first.tasks[1], 'Easy')
assert.equal(next.tasks[0].options[0].status, 'TimeExpired')
assert.notEqual(next.activeTask.condition, active.activeTask.condition)
sameTime(next.deadline, active.deadline)
const submissions = await Promise.all([
    submit(easy, first.tasks[1], 'Easy'),
    submit(easy, first.tasks[1], 'Easy'),
])
assert(submissions.every((x) => x.status === 'InProgress'))
await easy.client.get(easy.path + '/result', 409)
assert.equal((await easy.client.post(easy.path + '/finish')).status, 'Completed')
const easyReport = await easy.client.get(easy.path + '/result')
assert.deepEqual(
    [easyReport.total, easyReport.correct, easyReport.unanswered, easyReport.points],
    [2, 1, 1, 1],
)
assert.equal(easyReport.tasks[1].correctAnswer, null)
const editEasy = taskRoute(easy, first.tasks[1], 'answer/Easy')
await easy.client.put(editEasy, { answer: 'другой' }, 405)
await easy.client.post(editEasy, { answer: 'другой' }, [200, 409])
assert.equal(
    (await easy.client.get(easy.path + '/result')).tasks[1].studentAnswer,
    easyReport.tasks[1].studentAnswer,
)
await easy.client.post(taskRoute(easy, first.tasks[1], 'reveal/Easy'), undefined, 404)
assert(easyReport.tasks[1].condition.startsWith('Вариант Easy'))

const mediumAttempt = await medium.client.post(medium.path + '/begin')
assert(
    mediumAttempt.tasks.every(
        (x) => x.options
            .map((option) => option.difficulty)
            .join(',') === 'Medium,Hard',
    ),
)
await start(medium.client, medium, mediumAttempt.tasks[0], 'Easy', 404)
await start(medium.client, medium, mediumAttempt.tasks[0], 'Medium')
await submit(medium, mediumAttempt.tasks[0], 'Medium', '«Неверно»')
const mediumGrade =
    '/teacher/assignments/' + medium.id + '/tasks/' + mediumAttempt.tasks[0].id + '/points/Medium'
const unopenedGrade =
    '/teacher/assignments/' + medium.id + '/tasks/' + mediumAttempt.tasks[1].id + '/points/Medium'
await medium.client.put(mediumGrade, { points: 1 }, 403)
await teacher.put(unopenedGrade, { points: 1 }, 409)
await teacher.put(mediumGrade, { points: 2 }, 409)
await Promise.all([
    teacher.put(mediumGrade, { points: 1 }, 204),
    teacher.put(mediumGrade, { points: 1 }, 204),
])
await medium.client.post(medium.path + '/finish')
const mediumReport = await medium.client.get(medium.path + '/result')
assert.equal(mediumReport.incorrect, 1)
assert.equal(mediumReport.points, 1)
assert.equal(mediumReport.tasks.find((task) => task.studentAnswer === '«Неверно»').points, 1)
const hardAttempt = await hard.client.post(hard.path + '/begin')
assert(hardAttempt.tasks.every((x) => x.options.length === 1 && x.options[0].difficulty === 'Hard'))
await start(hard.client, hard, hardAttempt.tasks[0], 'Hard')
const parallelWork = await teacher.post('/teacher/tests', {
    ...config,
    title: 'Вторая работа ' + suffix,
    participantCount: 1,
})
await teacher.post(
    '/teacher/tests/' + parallelWork.id + '/publish',
    { assignments: [roster.assignments[2]] },
    204,
)
const parallelAssignment = (await hard.client.get('/student/assignments'))
    .find(
        (x) => x.title === parallelWork.title,
    )
const parallelPath = '/student/assignments/' + parallelAssignment.assignmentId
const parallelAttempt = await hard.client.post(parallelPath + '/begin')
await hard.client.post(
    parallelPath + '/tasks/' + parallelAttempt.tasks[0].id + '/begin',
    { difficulty: 'Hard' },
    409,
)
const lostFocus = { eventId: randomUUID(), round: hardAttempt.focusRound, source: 'window-blur' }
const firstLoss = await Promise.all([1, 2].map(() => hard.client.post(hard.path + '/visibility', lostFocus)))
assert(firstLoss.every((x) => x.status === 'InProgress' && x.focusLossCount === 1))
const secondLoss = await hard.client.post(hard.path + '/visibility', {
    ...lostFocus,
    eventId: randomUUID(),
    source: 'page-hidden',
})
assert.equal(secondLoss.status, 'InProgress')
assert.equal(secondLoss.focusLossCount, 2)
const thirdLoss = await hard.client.post(hard.path + '/visibility', {
    ...lostFocus,
    eventId: randomUUID(),
    source: 'both',
})
assert.equal(thirdLoss.status, 'Locked')
assert.equal(thirdLoss.focusLossCount, 3)
if (process.env.SCHOOLTEST_FIXTURE_PSQL) {
    assert(Number.isSafeInteger(hard.id))
    const sources = execFileSync(
        process.env.SCHOOLTEST_FIXTURE_PSQL,
        [
            '-w',
            '-At',
            '-v',
            'ON_ERROR_STOP=1',
            '-c',
            `
    SELECT CASE
      WHEN v."Description" LIKE '%(visibilitychange + blur)' THEN 'both'
      WHEN v."Description" LIKE '%(visibilitychange)' THEN 'page-hidden'
      WHEN v."Description" LIKE '%(blur)' THEN 'window-blur'
      ELSE 'unknown'
    END
    FROM "Violations" v
    JOIN "TestAttempts" a ON a."Id" = v."AttemptId"
    WHERE a."TestAssignmentId" = ${hard.id}
    ORDER BY v."Id"
  `,
        ],
        { encoding: 'utf8' },
    )
        .trim()
        .split(/\r?\n/)
    assert.deepEqual(sources, ['window-blur', 'page-hidden', 'both'])
}
const afterFocusLoss = new Client()
assert.equal((await afterFocusLoss.login(hard.account.login, password)).role, 'Student')
assert.equal((await afterFocusLoss.get(hard.path + '/attempt')).status, 'Locked')
await submit(hard, hardAttempt.tasks[0], 'Hard')
assert.equal((await hard.client.get(hard.path + '/result')).unanswered, 2)
const originalPiece = (await hard.client.get(hard.path + '/puzzle')).ownPiece.id
const choice = await any.client.post(any.path + '/begin')
await hard.client.post('/teacher/assignments/' + hard.id + '/resume', undefined, 403)
await teacher.post('/teacher/assignments/' + hard.id + '/resume', undefined, 204)
const pendingHard = await hard.client.get(hard.path + '/attempt')
assert.equal(pendingHard.status, 'ResumePending')
assert.equal(pendingHard.deadline, null)
assert.equal(pendingHard.focusLossCount, 0)
assert.equal(pendingHard.focusRound, hardAttempt.focusRound + 1)
assert.equal(pendingHard.tasks[0].options[0].status, 'Available')
const parallelAfterResume = await hard.client.get(parallelPath + '/attempt')
assert.equal(parallelAfterResume.status, 'InProgress')
sameTime(parallelAfterResume.deadline, parallelAttempt.deadline)
const classmateAfterResume = await any.client.get(any.path + '/attempt')
assert.equal(classmateAfterResume.status, 'InProgress')
sameTime(classmateAfterResume.deadline, choice.deadline)
await teacher.post('/teacher/assignments/' + hard.id + '/resume', undefined, 204)
assert.equal((await hard.client.get(hard.path + '/attempt')).focusRound, pendingHard.focusRound)
assert.equal((await hard.client.post(hard.path + '/visibility', lostFocus)).focusLossCount, 0)
await hard.client.post(parallelPath + '/finish')

assert(choice.tasks.every((task) => task.options.length === 3))
const begins = await Promise.all(choice.tasks.map((task) => start(any.client, any, task, 'Hard', [200, 409])))
assert.equal(begins.filter((x) => x.status === 'InProgress').length, 1)
assert.equal(begins.filter((x) => x.status === 409).length, 1)
const reopened = await any.client.get(any.path + '/attempt')
const selectedTask = reopened.tasks.find((x) => x.id === reopened.activeTask.taskId)
assert.equal(selectedTask.options.filter((x) => x.status === 'Available').length, 2)
await submit(any, selectedTask, 'Hard', '" да   ответ "')
await start(any.client, any, selectedTask, 'Easy')
await submit(any, selectedTask, 'Easy', '«да ответ»')
await start(any.client, any, selectedTask, 'Medium')
await submit(any, selectedTask, 'Medium', '“да ответ”')
await any.client.post(any.path + '/finish')
const allLevelsReport = await any.client.get(any.path + '/result')
assert.deepEqual([allLevelsReport.total, allLevelsReport.correct, allLevelsReport.points], [6, 3, 6])
assert(allLevelsReport.tasks.some((option) => option.studentAnswer === '«да ответ»'))
const second = await secondEasy.client.post(secondEasy.path + '/begin')
assert.deepEqual(
    second.tasks[0].options.map((option) => option.difficulty),
    ['Easy', 'Medium'],
)
await secondEasy.client.get(secondEasy.path + '/puzzle', 404)
const earlyPuzzle = await easy.client.get(easy.path + '/puzzle')
assert.equal(earlyPuzzle.status, 'Assembling')
assert(earlyPuzzle.awarded < students.length)
assert.equal(earlyPuzzle.slots.length, students.length)
const earlyPiece = earlyPuzzle.ownPiece.id
const teacherPuzzlePath = '/teacher/tests/' + work.id + '/puzzle'
const earlyTeacherPuzzle = await teacher.get(teacherPuzzlePath)
assert.equal(earlyTeacherPuzzle.title, work.title)
assert.equal(earlyTeacherPuzzle.puzzle.ownPiece, null)
assert.deepEqual(earlyTeacherPuzzle.puzzle.slots, earlyPuzzle.slots)
await easy.client.get(teacherPuzzlePath, 403)
await teacher.get(teacherPuzzlePath + '/pieces/' + earlyPiece + '/image', 404)
for (const slot of earlyPuzzle.slots) {
    const response = await easy.client.put(easy.path + '/puzzle/pieces/' + earlyPiece, slot, [200, 400])
    if (response.placed) break
}
assert.equal((await easy.client.get(easy.path + '/puzzle')).placed[0].id, earlyPiece)
assert.equal((await teacher.get(teacherPuzzlePath)).puzzle.placed[0].id, earlyPiece)
assert(Buffer.isBuffer(await teacher.get(teacherPuzzlePath + '/pieces/' + earlyPiece + '/image')))
await secondEasy.client.post(secondEasy.path + '/finish')
assert.equal((await secondEasy.client.get(secondEasy.path + '/puzzle')).placed[0].id, earlyPiece)
const waitingHard = await hard.client.get(hard.path + '/attempt')
assert.equal(waitingHard.status, 'ResumePending')
assert.equal(waitingHard.deadline, null)
await hard.client.post(hard.path + '/tasks/' + waitingHard.tasks[0].id + '/begin', { difficulty: 'Hard' })
assert.equal((await hard.client.get(hard.path + '/attempt')).deadline, null)
const [resumedHard, reopenedHard] = await Promise.all([
    hard.client.post(hard.path + '/begin'),
    hard.client.post(hard.path + '/begin'),
])
assert.equal(resumedHard.status, 'InProgress')
sameTime(resumedHard.deadline, reopenedHard.deadline)
assert(
    Math.abs(
        Date.parse(resumedHard.deadline) - Date.parse(resumedHard.serverTime) - config.totalTimeLimit * 1000,
    ) < 1000,
)
await start(hard.client, hard, resumedHard.tasks[0], 'Hard')
await submit(hard, resumedHard.tasks[0], 'Hard')
await hard.client.post(hard.path + '/finish')
assert.equal((await hard.client.get(hard.path + '/puzzle')).ownPiece.id, originalPiece)

const states = await Promise.all(students.map((x) => x.client.get(x.path + '/puzzle')))
assert(states.every((x) => x.status === 'Assembling'))
assert.equal(
    new Set([
        earlyPiece,
        ...states.slice(1)
            .map((x) => x.ownPiece.id)
    ]).size,
    students.length
)
assert.equal(states[0].slots.length, students.length)
assert.equal(
    states[0].slots.reduce((area, s) => area + s.width * s.height, 0),
    101 * 103,
)
for (let y = 0; y < 103; y++)
    for (let x = 0; x < 101; x++) {
        assert.equal(
            states[0].slots.filter((s) => x >= s.x && x < s.x + s.width && y >= s.y && y < s.y + s.height)
                .length,
            1,
        )
    }
await easy.client.get(easy.path + '/puzzle/pieces/' + states[1].ownPiece.id + '/image', 404)
await easy.client.put(easy.path + '/puzzle/pieces/' + states[1].ownPiece.id, { x: 0, y: 0 }, 404)

for (const [index, student] of students.entries()) {
    const state = states[index]
    if (!state.ownPiece) continue
    const endpoint = student.path + '/puzzle/pieces/' + state.ownPiece.id
    const buffer = await student.client.get(endpoint + '/image')
    assert.equal(buffer.readUInt32BE(16), state.ownPiece.width)
    assert.equal(buffer.readUInt32BE(20), state.ownPiece.height)
    let correctSlot
    for (const slot of state.slots) {
        const response = await student.client.put(endpoint, slot, [200, 400])
        if (response.placed) correctSlot = slot
        if (correctSlot) break
    }
    assert(correctSlot)
    await student.client.put(endpoint, correctSlot)
}
const completed = await easy.client.get(easy.path + '/puzzle')
assert.equal(completed.status, 'Completed')
assert.equal(completed.placed.length, students.length)
await teacher.post('/teacher/assignments/' + easy.id + '/resume', undefined, 204)
assert.equal((await easy.client.get(easy.path + '/attempt')).status, 'ResumePending')
const resumedEasy = await easy.client.post(easy.path + '/begin')
assert.equal(resumedEasy.tasks[1].options[0].status, 'Completed')
assert.equal(resumedEasy.tasks[1].options[0].studentAnswer, 'да   ОТВЕТ')
await easy.client.post(easy.path + '/finish')
assert.equal((await easy.client.get(easy.path + '/puzzle')).placed.length, students.length)
assert.equal((await teacher.get('/teacher/assignments/' + easy.id + '/result')).points, 1)
assert.equal((await teacher.get('/teacher/students/' + easy.account.id + '/results'))[0].points, 1)

const timed = await teacher.post('/teacher/tests', {
    ...config,
    title: 'Общий таймер ' + suffix,
    totalTimeLimit: 2,
    participantCount: 1,
})
await teacher.post('/teacher/tests/' + timed.id + '/publish', { assignments: [roster.assignments[2]] }, 204)
const timedAssignment = (await hard.client.get('/student/assignments'))
    .find((x) => x.title === timed.title)
const timedPath = '/student/assignments/' + timedAssignment.assignmentId
const timedStart = await hard.client.post(timedPath + '/begin')
const timedOption = await hard.client.post(timedPath + '/tasks/' + timedStart.tasks[0].id + '/begin', {
    difficulty: 'Hard',
})
sameTime(timedOption.activeTask.deadline, timedStart.deadline)
await wait(5500)
assert.equal(
    (await hard.client.get('/student/assignments'))
        .find(
            (x) => x.assignmentId === timedAssignment.assignmentId,
        ).status,
    'InProgress',
)
await hard.client.post(timedPath + '/tasks/' + timedStart.tasks[0].id + '/answer/Hard', {
    answer: 'ДА ответ',
})
await hard.client.get(timedPath + '/result', 409)
await hard.client.post(timedPath + '/finish')
const expired = await hard.client.get(timedPath + '/result')
assert.equal(expired.points, 0)
assert.equal(expired.status, 'Completed')

const pictureTopic = await teacher.post('/teacher/topics', { name: 'Задание с изображением ' + suffix })
await teacher.post('/teacher/bank', { topicId: pictureTopic.id, difficulty: 'Hard', correctAnswer: '2' }, 400)
const picture = new FormData()
picture.append('topicId', String(pictureTopic.id))
picture.append('difficulty', 'Hard')
picture.append('correctAnswer', '2')
picture.append('image', new Blob([png(87, 67)], { type: 'image/png' }), 'task.png')
const pictureItem = await teacher.post('/teacher/bank/with-image', picture)
assert.equal(pictureItem.hasImage, true)
assert.equal(pictureItem.condition, '')
assert.equal(
    (await teacher.get('/teacher/bank/' + pictureItem.id + '/image'))
        .readUInt32BE(16),
    87
)
await hard.client.get('/teacher/bank/' + pictureItem.id + '/image', 403)
const illustratedWork = await teacher.post('/teacher/tests', {
    ...config,
    title: 'Иллюстрация ' + suffix,
    participantCount: 1,
    tasks: [{ ...task, topicId: pictureTopic.id }],
})
await teacher.post(
    '/teacher/tests/' + illustratedWork.id + '/publish',
    { assignments: [roster.assignments[2]] },
    204,
)
const illustratedAssignment = (await hard.client.get('/student/assignments'))
    .find(
        (x) => x.title === illustratedWork.title,
    )
const illustratedPath = '/student/assignments/' + illustratedAssignment.assignmentId
const illustrated = await hard.client.post(illustratedPath + '/begin')
const illustration = illustratedPath + '/tasks/' + illustrated.tasks[0].id
const teacherReport = '/teacher/assignments/' + illustratedAssignment.assignmentId
const issued = await teacher.get(teacherReport + '/result')
assert.equal(issued.status, 'InProgress')
assert.equal(issued.tasks[0].hasImage, true)
assert.equal(
    (await teacher.get(teacherReport + '/tasks/' + illustrated.tasks[0].id + '/image/Hard'))
        .readUInt32BE(16),
    87,
)
await hard.client.get(teacherReport + '/tasks/' + illustrated.tasks[0].id + '/image/Hard', 403)
await hard.client.get(illustration + '/image/Hard', 404)
const openPicture = await hard.client.post(illustration + '/begin', { difficulty: 'Hard' })
assert.equal(openPicture.activeTask.hasImage, true)
assert.equal(
    (await hard.client.get(illustration + '/image/Hard'))
        .readUInt32BE(20),
    67
)
await medium.client.get(illustration + '/image/Hard', 404)
await hard.client.post(illustration + '/answer/Hard', { answer: '2' })
await hard.client.post(illustratedPath + '/finish')
const studentPictureResult = await hard.client.get(illustratedPath + '/result')
assert.equal(studentPictureResult.tasks[0].hasImage, true)
assert.equal(studentPictureResult.tasks[0].correctAnswer, null)
assert.equal(
    (await hard.client.get(illustration + '/image/Hard'))
        .readUInt32BE(16),
    87
)

await teacher.put('/teacher/students/' + easy.account.id, {
    firstName: 'Обновлённое',
    lastName: 'Имя',
    isActive: false,
})
await easy.client.get('/auth/me', 401)
await new Client()
    .login(easy.account.login, password, 401)
await teacher.put('/teacher/students/' + easy.account.id, {
    firstName: 'Обновлённое',
    lastName: 'Имя',
    isActive: true,
})
const newPassword = 'Aa2?' + randomUUID()
await teacher.put('/teacher/students/' + easy.account.id + '/password', { password: newPassword }, 204)
await new Client()
    .login(easy.account.login, password, 401)
const signedInAfterReset = new Client()
assert.equal((await signedInAfterReset.login(easy.account.login, newPassword)).role, 'Student')

const classroom = []
for (let index = 0; index < 14; index++) {
    const login = 'classroom-' + suffix + '-' + index
    const student = await teacher.post(
        '/teacher/students',
        { login, password, firstName: 'Класс', lastName: String(index) },
        201,
    )
    classroom.push({ client: new Client(), student, level: index % 2 ? 'Hard' : 'Medium' })
}
const classroomWork = await teacher.post('/teacher/tests', {
    ...config,
    title: 'Класс из 14 ' + suffix,
    participantCount: 14,
    tasks: [task],
})
await teacher.post(
    '/teacher/tests/' + classroomWork.id + '/publish',
    {
        assignments: classroom.map((x) => ({ studentId: x.student.id, allowedDifficulties: [x.level] })),
    },
    204,
)
await Promise.all(
    classroom.map(async ({ client, student }) => {
        assert.equal((await client.login(student.login, password)).role, 'Student')
    }),
)
const paths = await Promise.all(
    classroom.map(async ({ client }) => {
        const [assignment] = await client.get('/student/assignments')
        return '/student/assignments/' + assignment.assignmentId
    }),
)
const simultaneous = await Promise.all(
    classroom.map(({ client }, index) => client.post(paths[index] + '/begin')),
)
await Promise.all(
    classroom.map(({ client, level }, index) =>
        client.post(paths[index] + '/tasks/' + simultaneous[index].tasks[0].id + '/begin', {
            difficulty: level,
        }),
    ),
)
const classResults = await Promise.all(
    classroom.map(({ client, level }, index) =>
        client.post(paths[index] + '/tasks/' + simultaneous[index].tasks[0].id + '/answer/' + level, {
            answer: 'да ответ',
        }),
    ),
)
assert(classResults.every((x) => x.status === 'InProgress'))
const finishedClass = await Promise.all(
    classroom.map(({ client }, index) => client.post(paths[index] + '/finish')),
)
assert(finishedClass.every((x) => x.status === 'Completed'))
const classPuzzles = await Promise.all(
    classroom.map(({ client }, index) => client.get(paths[index] + '/puzzle')),
)
assert(classPuzzles.every((x) => x.status === 'Assembling' && x.awarded === 14 && x.slots.length === 14))
assert.equal(new Set(classPuzzles.map((x) => x.ownPiece.id)).size, 14)

for (const [count, rowSizes] of [
    [5, [3, 2]],
    [6, [3, 3]],
    [7, [4, 3]],
    [8, [4, 4]],
    [9, [3, 3, 3]],
    [10, [4, 3, 3]],
]) {
    const participants = classroom.slice(0, count)
    const title = 'Раскладка пазла ' + count + ' ' + suffix
    const work = await teacher.post('/teacher/tests', {
        ...config,
        title,
        participantCount: count,
        tasks: [task],
    })
    await teacher.post(
        '/teacher/tests/' + work.id + '/publish',
        {
            assignments: participants.map((x) => ({
                studentId: x.student.id,
                allowedDifficulties: [x.level],
            })),
        },
        204,
    )
    let firstPath
    for (const { client } of participants) {
        const assignment = (await client.get('/student/assignments'))
            .find((x) => x.title === title)
        const path = '/student/assignments/' + assignment.assignmentId
        firstPath ??= path
        await client.post(path + '/begin')
        await client.post(path + '/finish')
    }
    const { slots, width, height } = await participants[0].client.get(firstPath + '/puzzle')
    assert.equal(slots.length, count)
    const rows = [...new Set(slots.map((slot) => slot.y))].sort((a, b) => a - b)
    assert.deepEqual(
        rows.map((y) => slots.filter((slot) => slot.y === y).length),
        rowSizes,
    )
    assert(slots.every((s) => s.x >= 0 && s.y >= 0 && s.x + s.width <= width && s.y + s.height <= height))
    for (let y = 0; y < height; y++)
        for (let x = 0; x < width; x++) {
            assert.equal(
                slots.filter((s) => x >= s.x && x < s.x + s.width && y >= s.y && y < s.y + s.height).length,
                1,
            )
        }
}

const csvTopic = await teacher.post('/teacher/topics', { name: 'Импорт CSV ' + suffix })
function bankCsv(contents) {
    const form = new FormData()
    form.append('topicId', String(csvTopic.id))
    form.append('file', new Blob([contents], { type: 'text/csv' }), 'tasks.csv')
    return form
}
await teacher.post(
    '/teacher/bank/import',
    bankCsv('Difficulty,Condition,CorrectAnswer\nEasy,Первый,1\nUnknown,Второй,2'),
    400,
)
const csvBank = '/teacher/bank?topic=' + csvTopic.id
assert.equal((await teacher.get(csvBank)).length, 0)
const csv =
    '\uFEFFDifficulty;Condition;CorrectAnswer\r\nEasy;"Часть; первая\nЧасть ""вторая""";4\r\nHard;Другой вариант;2\r\n'
assert.equal((await teacher.post('/teacher/bank/import', bankCsv(csv))).count, 2)
const imported = await teacher.get(csvBank)
assert.equal(imported[0].condition, 'Часть; первая\nЧасть "вторая"')
await hard.client.request('/teacher/bank/' + imported[0].id, { method: 'DELETE', status: 403 })
await teacher.request('/teacher/bank/' + imported[0].id, { method: 'DELETE', status: 204 })
assert.equal((await teacher.request(csvBank, { method: 'DELETE' })).count, 1)
assert.equal((await teacher.get(csvBank)).length, 0)
await teacher.request('/teacher/bank?topic=' + topic.id, { method: 'DELETE' })
const archivedReport = await teacher.get('/teacher/assignments/' + easy.id + '/result')
assert.equal(archivedReport.points, 1)
assert(archivedReport.tasks.every((x) => x.condition.startsWith('Вариант Easy')))
assert(
    (await signedInAfterReset.get(easy.path + '/result')).tasks.every(
        (x) => x.condition.startsWith('Вариант Easy') && x.correctAnswer === null,
    ),
)

const lockedStudent = classroom[0].student
const csvLogin = 'csv-student-' + suffix
const csvPassword = ' Aa1;"Test",!' + randomUUID() + ' '
function studentCsv(contents) {
    const form = new FormData()
    form.append('file', new Blob([contents], { type: 'text/csv' }), 'students.csv')
    return form
}
const csvHeader = '\uFEFFFirstName;LastName;Login;Password\r\n'
const studentCsvRow = 'Анна;Тестова;' + csvLogin + ';"' + csvPassword.replaceAll('"', '""') + '"\r\n'
await hard.client.post('/teacher/students/import', studentCsv(csvHeader + studentCsvRow), 403)
const invalidImport = await teacher.post(
    '/teacher/students/import',
    studentCsv(csvHeader + studentCsvRow + 'Вера;Тестова;weak-' + suffix + ';abc\r\n'),
    400,
)
assert(invalidImport.title.includes('Строка 3'))
assert(
    !(await teacher.get('/teacher/students'))
        .some((x) => x.login === csvLogin)
)
assert.equal((await teacher.post('/teacher/students/import', studentCsv(csvHeader + studentCsvRow))).count, 1)
assert.equal(
    (await new Client()
        .login(csvLogin, csvPassword)).role,
    'Student'
)
await teacher.post('/teacher/students/import', studentCsv(csvHeader + studentCsvRow), 400)
if (process.env.SCHOOLTEST_FIXTURE_PSQL) {
    const legacy = (await teacher.get('/teacher/students'))
        .find((student) => student.login === csvLogin)
    assert(Number.isSafeInteger(legacy.id) && /^csv-student-[a-f0-9]+$/.test(csvLogin))
    execFileSync(
        process.env.SCHOOLTEST_FIXTURE_PSQL,
        [
            '-w',
            '-v',
            'ON_ERROR_STOP=1',
            '-c',
            `
    UPDATE "AspNetUsers" SET "IsArchived" = TRUE, "IsActive" = FALSE WHERE "Id" = ${legacy.id}
  `,
        ],
        { stdio: 'pipe' },
    )
    assert.equal(
        (await teacher.post('/teacher/students/import', studentCsv(csvHeader + studentCsvRow))).count,
        1,
    )
    const recreated = (await teacher.get('/teacher/students'))
        .find((student) => student.login === csvLogin)
    assert.notEqual(recreated.id, legacy.id)
}

for (let index = 0; index < 5; index++) {
    await new Client()
        .login(lockedStudent.login, 'Wrong' + password, 401)
}
await new Client()
    .login(lockedStudent.login, password, 401)

const removed = classroom[1]
const studentUrl = '/teacher/students/' + removed.student.id
await removed.client.request(studentUrl, { method: 'DELETE', status: 403 })
await teacher.request(studentUrl, { method: 'DELETE', status: 204 })
assert(
    !(await teacher.get('/teacher/students'))
        .some((x) => x.id === removed.student.id)
)
await removed.client.get('/auth/me', 401)
await new Client()
    .login(removed.student.login, password, 401)
const replacementPassword = 'New1!' + randomUUID()
const replacement = await teacher.post(
    '/teacher/students',
    {
        login: removed.student.login.toUpperCase(),
        password: replacementPassword,
        firstName: 'Новый',
        lastName: 'Ученик',
    },
    201,
)
assert.notEqual(replacement.id, removed.student.id)
const replacementClient = new Client()
assert.equal((await replacementClient.login(removed.student.login, replacementPassword)).role, 'Student')
assert.deepEqual(await replacementClient.get('/student/assignments'), [])
await removed.client.get('/auth/me', 401)
assert(
    (await teacher.get('/teacher/tests/' + classroomWork.id + '/results'))
        .some(
            (x) => x.studentId === removed.student.id,
        ),
)
await teacher.request('/teacher/tests/' + classroomWork.id, { method: 'DELETE', status: 204 })
assert(
    !(await teacher.get('/teacher/tests'))
        .some((x) => x.id === classroomWork.id)
)
assert(
    !(await classroom[2].client.get('/student/assignments'))
        .some((x) => x.title === classroomWork.title)
)
await classroom[2].client.get(paths[2] + '/attempt', 404)
await classroom[2].client.get(paths[2] + '/result', 404)
await classroom[2].client.get(paths[2] + '/puzzle', 404)

console.log(
    'PASS: authentication, roles, CSRF, account management, ownership, publication, random variants, deadlines, concurrent submissions, results, rectangular crops, awards, persistent puzzle, CSV import and bank deletion.',
)
console.log(
    'PASS: difficulty combinations, independent variants, guarded task images, immutable answers and early puzzle placement.',
)
console.log(
    'PASS: manual finish, third focus loss, duplicate-event rejection, teacher resume and preserved puzzle.',
)
console.log('PASS: 14 parallel PostgreSQL-backed student attempts and 14 unique puzzle awards.')
