/**
 * dsh-yanhand v0.1 —— yanhand
 *
 * 做什么：
 *   给 agent 一套「看得见的手」：虚拟指针 + 虚拟键盘 + 视界面板（转译桌面）。
 *   真正的键鼠操作通过命名管道发给 bin/yanhand.exe：
 *     - move / click / key / type / scroll：操作（默认隔空发窗口消息，不碰用户的真实指针）
 *     - read：读当前焦点窗口的 UIA 控件文本（数据，不是截图）
 *     - vision on/off：显示/收起「视界」面板
 *
 * 为什么走管道：
 *   操作和显示在同一个进程里、同一份状态；插件只做转发和管理，不重复实现。
 *
 * 关于「不碰用户指针」：
 *   click 默认 mode=msg（PostMessage 到目标窗口，真实指针不动）；
 *   mode=real 才短暂借真实指针（兼容游戏类窗口，用完立刻还原）。
 */
import { existsSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import net from 'node:net'
import { spawn, execFileSync } from 'node:child_process'

export const name = 'dsh-yanhand'

const HERE = dirname(fileURLToPath(import.meta.url))
const ROOT = join(HERE, '..')
const BIN = join(ROOT, 'bin')
const PIPE = '\\\\.\\pipe\\yanhand'

const DEFAULTS = { enabled: true, autoStart: true }

function log(msg) {
  try { console.log('[dsh-yanhand] ' + msg) } catch { /* ignore */ }
}

function sendCommand(cmd) {
  return new Promise((resolve) => {
    let sock
    try {
      sock = net.connect(PIPE)
    } catch {
      resolve(null)
      return
    }
    let buf = ''
    let done = false
    const finish = (v) => {
      if (done) return
      done = true
      try { sock.destroy() } catch { /* ignore */ }
      resolve(v)
    }
    sock.setEncoding('utf8')
    sock.on('connect', () => { try { sock.write(cmd + '\n') } catch { finish(null) } })
    sock.on('data', (d) => { buf += d })
    sock.on('end', () => finish(buf.trim()))
    sock.on('close', () => finish(buf.trim()))
    sock.on('error', () => finish(null))
    setTimeout(() => finish(buf.trim() || null), 5000)
  })
}

function isRunning() {
  try {
    const out = execFileSync('tasklist', ['/FI', 'IMAGENAME eq yanhand.exe'], { encoding: 'utf8', windowsHide: true })
    return out.toLowerCase().includes('yanhand.exe')
  } catch {
    return false
  }
}

function startHand() {
  if (isRunning()) return { ok: true, already: true }
  const exe = join(BIN, 'yanhand.exe')
  if (!existsSync(exe)) return { ok: false, error: '缺少 bin/yanhand.exe' }
  const child = spawn(exe, [], { detached: true, stdio: 'ignore', cwd: BIN })
  child.unref()
  log('已拉起 yanhand.exe pid=' + child.pid)
  return { ok: true, pid: child.pid }
}

function registerTool(ctx, config, logger) {
  const tools = ctx.get?.('tools')
  if (!tools?.register) {
    logger.info?.('[dsh-yanhand] tools 服务不可用，yanhand 工具未注册')
    return
  }

  tools.register({
    name: 'yanhand',
    description:
      'yanhand：一套独立的虚拟键鼠 + 视界面板。' +
      'op=start 拉起程序（之后 move/click/key/type/scroll 是在电脑上真正操作，默认不碰用户的真实指针）；' +
      'op=read 读当前焦点窗口的控件文本（UIA 数据，不是截图）；' +
      'op=vision_on/vision_off 显示或收起「视界」面板，用户能实时看到你认到了哪些窗口、光标在哪、最近做了什么；' +
      'op=status 看是否在跑。坐标为屏幕像素。',
    parameters: {
      type: 'object',
      properties: {
        op: {
          type: 'string',
          enum: ['status', 'start', 'stop', 'move', 'click', 'key', 'type', 'scroll', 'read', 'vision_on', 'vision_off'],
          description: '要做什么',
        },
        x: { type: 'number', description: '屏幕 x（move/click 用）' },
        y: { type: 'number', description: '屏幕 y（move/click 用）' },
        text: { type: 'string', description: 'type 的文字；key 时可填 up' },
        vk: { type: 'number', description: '虚拟键码（key 用）' },
        btn: { type: 'number', description: '点击键：1 左 2 中 3 右（默认 1）' },
        mode: { type: 'string', enum: ['msg', 'real'], description: 'click 方式：msg 隔空（默认，不碰真实指针）／real 短暂借指针' },
        dy: { type: 'number', description: '滚轮量（正数向上）' },
      },
      required: ['op'],
      additionalProperties: false,
    },
    output: {
      schema: {
        type: 'object',
        properties: { ok: { type: 'boolean' }, reply: { type: 'string' } },
        required: ['ok'],
        additionalProperties: false,
      },
      render: (_args, value) => [{ type: 'text', text: String(value.reply ?? '') }],
    },
    async execute(args) {
      const op = String(args.op || '')
      try {
        if (op === 'start') {
          const r = startHand()
          return { ok: !!r.ok, reply: r.ok ? (r.already ? 'yanhand已经在跑' : '已拉起yanhand，PID ' + r.pid) : '拉起失败：' + r.error }
        }
        if (op === 'stop') {
          try { execFileSync('taskkill', ['/F', '/IM', 'yanhand.exe'], { windowsHide: true }) } catch { /* ignore */ }
          return { ok: true, reply: 'yanhand已停止' }
        }
        if (op === 'status') {
          return { ok: true, reply: isRunning() ? 'yanhand在跑' : 'yanhand没在跑（op=start 拉起）' }
        }

        let cmd = ''
        if (op === 'move') {
          if (args.x == null || args.y == null) return { ok: false, reply: 'move 需要 x、y' }
          cmd = 'move ' + Math.round(args.x) + ' ' + Math.round(args.y)
        } else if (op === 'click') {
          cmd = 'click'
          if (args.x != null && args.y != null) cmd += ' ' + Math.round(args.x) + ' ' + Math.round(args.y)
          cmd += ' ' + (args.btn || 1) + ' ' + (args.mode || 'msg')
        } else if (op === 'key') {
          if (args.vk == null) return { ok: false, reply: 'key 需要 vk' }
          cmd = 'key ' + Math.round(args.vk) + (args.text === 'up' ? ' up' : '')
        } else if (op === 'type') {
          cmd = 'type ' + (args.text || '')
        } else if (op === 'scroll') {
          cmd = 'scroll ' + Math.round(args.dy || 0)
        } else if (op === 'read') {
          cmd = 'read'
        } else if (op === 'vision_on') {
          cmd = 'vision on'
        } else if (op === 'vision_off') {
          cmd = 'vision off'
        } else {
          return { ok: false, reply: '不认识的 op：' + op }
        }

        if (!isRunning()) {
          const r = startHand()
          if (!r.ok) return { ok: false, reply: 'yanhand没在跑，拉起失败：' + r.error }
          await new Promise((res) => setTimeout(res, 900))
        }

        const reply = await sendCommand(cmd)
        if (reply === null) return { ok: false, reply: '管道没通（yanhand还在启动？稍后再试，或 op=start）' }
        return { ok: true, reply: reply.length > 3000 ? reply.slice(0, 3000) + '…' : reply }
      } catch (err) {
        return { ok: false, reply: '出错：' + (err?.message ?? String(err)) }
      }
    },
  })
}

export function apply(ctx, config = {}) {
  const cfg = { ...DEFAULTS, ...(config || {}) }
  const logger = ctx.logger || console
  if (cfg.enabled === false) {
    logger.info?.('[dsh-yanhand] 已禁用')
    return
  }
  if (process.platform !== 'win32') {
    logger.warn?.('[dsh-yanhand] 只支持 Windows（需要 .NET Framework 4 与 Win32 API），当前平台是 ' + process.platform + '，不启动')
    return
  }
  registerTool(ctx, cfg, logger)

  if (cfg.autoStart) {
    const t = setTimeout(() => {
      try {
        const r = startHand()
        if (r.ok) log(r.already ? 'yanhand已在跑' : 'yanhand已自动拉起')
      } catch (err) {
        log('autostart 失败：' + (err?.message ?? err))
      }
    }, 2000)
    if (typeof ctx.effect === 'function') {
      ctx.effect(() => () => clearTimeout(t))
    }
  }

  logger.info?.('[dsh-yanhand] v0.1 已加载')
}
