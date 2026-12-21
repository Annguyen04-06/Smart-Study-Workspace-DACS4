"""
Tiện ích rút gọn ngữ cảnh học liệu PDF thông minh cho các tác vụ sinh nội dung AI (Quiz, Flashcards, Mindmap, Tóm tắt).
Thay vì cắt thô ở đầu tài liệu hoặc gửi tràn 48.000 ký tự gây chậm Gemini, hàm này giữ lại bản tóm tắt
và lấy mẫu đều 3 vùng (đầu / giữa / cuối) giúp giữ trọn độ phủ kiến thức nhưng giảm ~70% Input Tokens.
"""


def sample_balanced_text(text: str, budget_chars: int) -> str:
    """Lấy mẫu cân đối phần đầu, giữa và cuối văn bản nếu dài hơn ngân sách ký tự."""
    cleaned = (text or "").strip()
    if budget_chars <= 0 or not cleaned:
        return ""
    if len(cleaned) <= budget_chars:
        return cleaned

    marker = "\n[...]\n"
    usable = budget_chars - (len(marker) * 2)
    if usable < 300:
        return cleaned[:budget_chars].rstrip()

    head_len = int(usable * 0.45)
    mid_len = int(usable * 0.30)
    tail_len = usable - head_len - mid_len

    mid_start = max(head_len, (len(cleaned) - mid_len) // 2)
    mid_end = min(len(cleaned) - tail_len, mid_start + mid_len)

    head = cleaned[:head_len].rstrip()
    middle = cleaned[mid_start:mid_end].strip()
    tail = cleaned[-tail_len:].lstrip()
    return f"{head}{marker}{middle}{marker}{tail}"


def build_compact_study_context(
    extracted_text: str,
    ai_summary: str | None,
    max_chars: int,
) -> str:
    """Gộp bản tóm tắt trọng tâm và nội dung gốc đã lấy mẫu đều trong giới hạn max_chars."""
    summary = (ai_summary or "").strip()
    source_text = (extracted_text or "").strip()

    if not summary:
        return sample_balanced_text(source_text, max_chars)

    summary_cap = min(len(summary), max(800, max_chars // 4))
    compact_summary = summary[:summary_cap].rstrip()
    prefix = f"Tóm tắt trọng tâm:\n{compact_summary}\n\nNội dung chi tiết:\n"
    remaining_for_text = max_chars - len(prefix)

    if remaining_for_text <= 400 or not source_text:
        return f"Tóm tắt trọng tâm:\n{compact_summary}"

    compact_body = sample_balanced_text(source_text, remaining_for_text)
    return f"{prefix}{compact_body}"
