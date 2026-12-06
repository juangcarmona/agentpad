#!/usr/bin/env python3
"""AgentPad MCP Server (Model Context Protocol over stdio, zero third-party dependencies).

Exposes physical Logitech MX Creative Keypad & Dialpad tools to AI coding agents:
  • agentpad_ask          — multiple-choice question (A–G) with ★ Recommended highlight on the 9 LCD keys
  • agentpad_confirm      — 1-tap Approve / Reject confirmation on the keypad
  • agentpad_status       — live agent / sub-agent key status + 0–100% progress bar
  • agentpad_get_steering — read physical MX Creative Dialpad autonomy mode & effort depth
  • agentpad_list_agents  — inspect all active agent sessions & pending keypad questions
"""
import json
import os
import re
import sys
import time
import uuid
from pathlib import Path

ROOT = Path(os.environ.get("AGENTPAD_HOME") or (Path.home() / ".agentboard"))
SLOTS_DIR = ROOT / "slots"
QUESTIONS_DIR = ROOT / "questions"
ANSWERS_DIR = ROOT / "answers"
MODE_FILE = ROOT / "mode.json"


def sanitize_key(s: str) -> str:
    return re.sub(r"[^A-Za-z0-9_.-]", "_", s or "agent")


def atomic_write(path: Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.parent / f".tmp.{uuid.uuid4().hex}"
    tmp.write_text(json.dumps(data, separators=(",", ":")), encoding="utf-8")
    try:
        os.chmod(tmp, 0o600)
    except OSError:
        pass
    tmp.replace(path)


def detect_tty_and_pid() -> tuple[str, int]:
    tty = ""
    ppid = os.getppid()
    if sys.platform != "win32" and ppid > 1:
        try:
            import subprocess
            out = subprocess.check_output(["ps", "-o", "tty=", "-p", str(ppid)], stderr=subprocess.DEVNULL, text=True).strip()
            if out and out not in ("?", "??"):
                tty = out if out.startswith("/dev/") else f"/dev/{out}"
        except Exception:
            pass
    return tty, ppid if ppid > 1 else 0


def update_slot(
    state: str,
    detail: str = "",
    progress: int | None = None,
    agent_id: str = "",
    parent_id: str = "",
    role: str = "",
    project: str = "",
    tool: str = "",
) -> dict:
    cwd = os.getcwd()
    tool_name = tool or os.environ.get("AGENTPAD_TOOL") or "mcp"
    proj = project or os.environ.get("AGENTPAD_NAME") or Path(cwd).name or "workspace"
    aid = agent_id or os.environ.get("AGENTPAD_ID") or f"{tool_name}-{Path(cwd).name}"
    parent = parent_id or os.environ.get("AGENTPAD_PARENT") or ""
    session = parent if parent else aid
    sub_id = aid if parent else ""
    raw_key = f"{session}--{sub_id}" if sub_id else session
    key = sanitize_key(raw_key)
    slot_file = SLOTS_DIR / f"{key}.json"

    if state == "end":
        slot_file.unlink(missing_ok=True)
        if not sub_id:
            for sub in SLOTS_DIR.glob(f"{sanitize_key(session)}--*.json"):
                sub.unlink(missing_ok=True)
        return {"ok": True, "key": key, "removed": True}

    state_map = {
        "working": "running",
        "running": "running",
        "wait": "needs_you",
        "needs_you": "needs_you",
        "done": "done",
        "error": "error",
        "idle": "idle",
    }
    mapped = state_map.get(state, "running")
    now = int(time.time())
    prev = {}
    if slot_file.exists():
        try:
            prev = json.loads(slot_file.read_text(encoding="utf-8"))
        except Exception:
            prev = {}

    beats = [int(b) for b in prev.get("beats", []) if isinstance(b, (int, float)) and int(b) > now - 120]
    if mapped == "running":
        beats.append(now)
    beats = beats[-24:]

    tty, pid = detect_tty_and_pid()
    rec = {
        "tool": tool_name,
        "kind": "subagent" if sub_id else "session",
        "session": session,
        "agent": sub_id,
        "agent_type": role or prev.get("agent_type", "") or sub_id,
        "project": proj,
        "cwd": cwd,
        "state": mapped,
        "event": "MCP",
        "detail": (detail or "")[:160],
        "tty": tty or prev.get("tty", ""),
        "pid": pid or prev.get("pid", 0),
        "ts": now,
        "since": prev.get("since", now) if prev.get("state") == mapped else now,
        "beats": beats,
    }
    if progress is not None:
        rec["progress"] = max(0, min(100, int(progress)))
    elif mapped == "running" and "progress" in prev:
        rec["progress"] = prev["progress"]

    atomic_write(slot_file, rec)
    return {"ok": True, "key": key, "state": mapped, "progress": rec.get("progress")}


def ask_keypad(
    question: str,
    options: list,
    recommended=None,
    project: str = "",
    tool: str = "",
    timeout_seconds: int = 300,
) -> dict:
    if not options or len(options) < 2:
        raise ValueError("options must contain between 2 and 7 choices")

    norm_opts = []
    rec_idx = recommended if isinstance(recommended, int) else -1
    rec_str = recommended.strip().lower() if isinstance(recommended, str) else ""

    for idx, item in enumerate(options[:7]):
        if isinstance(item, str):
            label = item.strip()
            detail = ""
            is_rec = (idx == rec_idx) or (bool(rec_str) and label.lower() == rec_str)
        elif isinstance(item, dict):
            label = str(item.get("label") or item.get("title") or "").strip()
            detail = str(item.get("detail") or "").strip()
            is_rec = bool(item.get("recommended")) or (idx == rec_idx)
        else:
            continue

        if label.lower().startswith("(recommended)"):
            is_rec = True
            label = label[len("(recommended)"):].strip()
        if label:
            norm_opts.append({"label": label, "detail": detail, "recommended": is_rec})

    if len(norm_opts) < 2:
        raise ValueError("At least 2 non-empty options are required")

    cwd = os.getcwd()
    tool_name = tool or os.environ.get("AGENTPAD_TOOL") or "mcp"
    proj = project or os.environ.get("AGENTPAD_NAME") or Path(cwd).name or "question"
    tty, pid = detect_tty_and_pid()
    now = int(time.time())
    timeout = max(5, min(3600, int(timeout_seconds or 300)))
    qid = f"q-{now}-{uuid.uuid4().hex[:8]}"

    q_file = QUESTIONS_DIR / f"{qid}.json"
    a_file = ANSWERS_DIR / f"{qid}.json"
    a_file.unlink(missing_ok=True)

    atomic_write(
        q_file,
        {
            "id": qid,
            "session": f"{tool_name}-{proj}",
            "tool": tool_name,
            "project": proj,
            "question": question.strip(),
            "options": norm_opts,
            "tty": tty,
            "pid": pid,
            "ts": now,
            "expires": now + timeout,
        },
    )

    deadline = time.monotonic() + timeout
    try:
        while time.monotonic() < deadline:
            if a_file.exists():
                try:
                    ans = json.loads(a_file.read_text(encoding="utf-8"))
                    a_file.unlink(missing_ok=True)
                    q_file.unlink(missing_ok=True)
                    return ans
                except Exception:
                    pass
            time.sleep(0.12)
    finally:
        q_file.unlink(missing_ok=True)

    return {
        "id": qid,
        "selected_index": -1,
        "selected_option": "",
        "recommended": False,
        "cancelled": True,
        "reason": "timeout",
    }


def read_steering() -> dict:
    if MODE_FILE.exists():
        try:
            d = json.loads(MODE_FILE.read_text(encoding="utf-8"))
            return {
                "mode": d.get("mode", "standard"),
                "effort": d.get("effort", "balanced"),
                "ts": d.get("ts", 0),
            }
        except Exception:
            pass
    return {"mode": "standard", "effort": "balanced", "ts": 0}


def list_agents() -> dict:
    agents = []
    if SLOTS_DIR.exists():
        for f in sorted(SLOTS_DIR.glob("*.json")):
            try:
                agents.append(json.loads(f.read_text(encoding="utf-8")))
            except Exception:
                pass
    questions = []
    if QUESTIONS_DIR.exists():
        for f in sorted(QUESTIONS_DIR.glob("*.json")):
            try:
                questions.append(json.loads(f.read_text(encoding="utf-8")))
            except Exception:
                pass
    return {"agents": agents, "pending_questions": questions, "steering": read_steering()}


TOOLS = [
    {
        "name": "agentpad_ask",
        "description": "Display a multiple-choice question (options A–G) on the user's Logitech MX Creative Keypad and wait for their physical button press. Supports highlighting a recommended option (★ REC). If the user taps 'Type in terminal', returns cancelled=true with reason='terminal'.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "question": {"type": "string", "description": "Concise question shown on Key 1 (e.g. 'Auth token storage?')"},
                "options": {
                    "type": "array",
                    "minItems": 2,
                    "maxItems": 7,
                    "items": {"type": "string"},
                    "description": "2 to 7 short option labels mapped to Keys 2..8 (A..G)",
                },
                "recommended": {
                    "type": ["integer", "string"],
                    "description": "Optional 0-based index (or exact label) of the recommended choice to highlight with ★ REC",
                },
                "project": {"type": "string", "description": "Optional project title shown on the question card"},
                "tool": {"type": "string", "description": "Optional tool name for the badge (e.g. claude, agy, codex, cursor)"},
                "timeout_seconds": {"type": "integer", "default": 300, "description": "Seconds to wait before timing out"},
            },
            "required": ["question", "options"],
        },
    },
    {
        "name": "agentpad_confirm",
        "description": "Ask a quick 1-tap Approve / Reject question on the MX Creative Keypad (Approve highlighted as ★ REC by default) and wait for the user's button press.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "question": {"type": "string", "description": "Short confirmation prompt (e.g. 'Drop legacy users_old table?')"},
                "approve_label": {"type": "string", "default": "Approve"},
                "reject_label": {"type": "string", "default": "Reject"},
                "recommend_approve": {"type": "boolean", "default": True},
                "timeout_seconds": {"type": "integer", "default": 300},
            },
            "required": ["question"],
        },
    },
    {
        "name": "agentpad_status",
        "description": "Update this agent's (or a helper sub-agent's) live key on the MX Creative Keypad, including an optional 0–100% progress bar.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "state": {"type": "string", "enum": ["working", "wait", "done", "error", "end"]},
                "detail": {"type": "string", "description": "Short current action, question, or completion summary"},
                "progress": {"type": "integer", "minimum": 0, "maximum": 100, "description": "Optional percentage progress bar (0–100)"},
                "agent_id": {"type": "string", "description": "Optional stable agent identifier"},
                "parent_id": {"type": "string", "description": "Optional parent session ID when reporting a sub-agent"},
                "role": {"type": "string", "description": "Optional sub-agent role title (e.g. 'reviewer')"},
                "project": {"type": "string"},
                "tool": {"type": "string"},
            },
            "required": ["state"],
        },
    },
    {
        "name": "agentpad_get_steering",
        "description": "Read the user's physical MX Creative Dialpad steering settings: autonomy 'mode' (plan | careful | standard | autopilot) and reasoning 'effort' (fast | balanced | deep | max).",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "agentpad_list_agents",
        "description": "List all active coding agent sessions, sub-agents, pending keypad questions, and steering settings on the user's AgentPad.",
        "inputSchema": {"type": "object", "properties": {}},
    },
]

RESOURCES = [
    {
        "uri": "agentpad://steering",
        "name": "AgentPad Dialpad Steering Mode",
        "description": "Current physical autonomy mode and effort depth set on the MX Creative Dialpad",
        "mimeType": "application/json",
    },
    {
        "uri": "agentpad://board",
        "name": "AgentPad Live Board State",
        "description": "Active agent slots and pending keypad questions",
        "mimeType": "application/json",
    },
]


def handle_call(name: str, args: dict) -> dict:
    if name == "agentpad_ask":
        res = ask_keypad(
            question=args["question"],
            options=args["options"],
            recommended=args.get("recommended"),
            project=args.get("project", ""),
            tool=args.get("tool", ""),
            timeout_seconds=args.get("timeout_seconds", 300),
        )
        return {"content": [{"type": "text", "text": json.dumps(res)}]}

    if name == "agentpad_confirm":
        approve = args.get("approve_label") or "Approve"
        reject = args.get("reject_label") or "Reject"
        rec = 0 if args.get("recommend_approve", True) else 1
        res = ask_keypad(
            question=args["question"],
            options=[approve, reject],
            recommended=rec,
            timeout_seconds=args.get("timeout_seconds", 300),
        )
        res["approved"] = (not res.get("cancelled")) and res.get("selected_index") == 0
        return {"content": [{"type": "text", "text": json.dumps(res)}]}

    if name == "agentpad_status":
        res = update_slot(
            state=args["state"],
            detail=args.get("detail", ""),
            progress=args.get("progress"),
            agent_id=args.get("agent_id", ""),
            parent_id=args.get("parent_id", ""),
            role=args.get("role", ""),
            project=args.get("project", ""),
            tool=args.get("tool", ""),
        )
        return {"content": [{"type": "text", "text": json.dumps(res)}]}

    if name == "agentpad_get_steering":
        return {"content": [{"type": "text", "text": json.dumps(read_steering())}]}

    if name == "agentpad_list_agents":
        return {"content": [{"type": "text", "text": json.dumps(list_agents())}]}

    raise ValueError(f"Unknown tool: {name}")


def handle_request(msg: dict) -> dict | None:
    method = msg.get("method", "")
    req_id = msg.get("id")
    params = msg.get("params") or {}

    if req_id is None:
        return None  # JSON-RPC notification

    try:
        if method == "initialize":
            proto = params.get("protocolVersion") or "2024-11-05"
            result = {
                "protocolVersion": proto,
                "capabilities": {"tools": {}, "resources": {}},
                "serverInfo": {"name": "agentpad", "version": "0.2.0"},
            }
        elif method == "ping":
            result = {}
        elif method == "tools/list":
            result = {"tools": TOOLS}
        elif method == "tools/call":
            result = handle_call(params.get("name", ""), params.get("arguments") or {})
        elif method == "resources/list":
            result = {"resources": RESOURCES}
        elif method == "resources/read":
            uri = params.get("uri", "")
            data = read_steering() if uri == "agentpad://steering" else list_agents()
            result = {"contents": [{"uri": uri, "mimeType": "application/json", "text": json.dumps(data)}]}
        else:
            return {"jsonrpc": "2.0", "id": req_id, "error": {"code": -32601, "message": f"Method not found: {method}"}}

        return {"jsonrpc": "2.0", "id": req_id, "result": result}
    except Exception as exc:
        return {
            "jsonrpc": "2.0",
            "id": req_id,
            "result": {"content": [{"type": "text", "text": f"Error: {exc}"}], "isError": True},
        }


def main() -> None:
    # Supports both newline-delimited JSON-RPC (modern MCP stdio) and Content-Length headers.
    stdin = sys.stdin.buffer
    stdout = sys.stdout.buffer
    while True:
        line = stdin.readline()
        if not line:
            break
        stripped = line.strip()
        if not stripped:
            continue

        use_headers = False
        if stripped.lower().startswith(b"content-length:"):
            use_headers = True
            length = int(stripped.split(b":", 1)[1].strip())
            while True:
                hdr = stdin.readline()
                if not hdr or hdr in (b"\r\n", b"\n"):
                    break
            body = stdin.read(length)
        else:
            body = stripped

        try:
            msg = json.loads(body.decode("utf-8"))
        except Exception:
            continue

        resp = handle_request(msg)
        if resp is not None:
            out = json.dumps(resp, separators=(",", ":")).encode("utf-8")
            if use_headers:
                stdout.write(f"Content-Length: {len(out)}\r\n\r\n".encode("ascii") + out)
            else:
                stdout.write(out + b"\n")
            stdout.flush()


if __name__ == "__main__":
    main()
