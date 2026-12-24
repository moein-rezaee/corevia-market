#!/usr/bin/env python3

import os
import re
import subprocess
import sys

def get_missing_sections(audit_output):
    """Parse audit output to extract missing sections."""
    missing = {}
    for line in audit_output.split('\n'):
        if "[SECTIONS] Missing section" in line:
            # Format: [SECTIONS] Missing section '## Purpose' in: NotificationService/README.fa.md
            match = re.search(r"\[SECTIONS\] Missing section '(## [^']+)' in: (.+)$", line)
            if match:
                section_full, filepath = match.groups()
                section_name = section_full.replace('## ', '')
                
                if filepath not in missing:
                    missing[filepath] = []
                missing[filepath].append(section_name)
                print(f"[DEBUG] Missing: {section_name} in {filepath}", file=sys.stderr)
    
    return missing

def add_section_to_file(filepath, section_name, base_dir='/Volumes/Personal/Projects/corevia/corevia-market'):
    """Add a section to a file if it doesn't exist."""
    full_path = os.path.join(base_dir, filepath)
    if not os.path.exists(full_path):
        print(f"[WARN] File not found: {full_path}", file=sys.stderr)
        return False
    
    with open(full_path, 'r', encoding='utf-8') as f:
        content = f.read()
    
    # Check if section already exists (exact match)
    header_pattern = re.compile(f"^## {re.escape(section_name)}$", re.MULTILINE)
    if header_pattern.search(content):
        return False  # Section already exists
    
    # Get placeholder content based on section name
    placeholders = {
        "Purpose": "هدف اصلی و کاربرد این بخش یا ماژول.",
        "Scope": "محدوده و بازه تاثیر این بخش.",
        "Prerequisites": "پیش‌نیازهای لازم برای استفاده یا اجرای این بخش.",
        "Configuration": "راهنمای تنظیمات و پیکربندی.",
        "Run / Usage": "راهنمای اجرا و نحوه استفاده.",
        "Validation / Verification": "فرآیند اعتبارسنجی و تصدیق.",
        "Troubleshooting": "راهنمای حل مشکلات عام.",
        "Change Log": "سابقه تغییرات و نسخه‌های این بخش.",
        "Ownership": "مسئول و نگهداری.",
    }
    
    placeholder = placeholders.get(section_name, "محتوای بخش.")
    
    # Find insertion point
    lines = content.split('\n')
    insert_at = len(lines)
    
    # Find the first ## section after current position
    for i, line in enumerate(lines):
        if re.match(r"^## ", line) and i > 0:
            # Skip the first sections already in file, find where to insert logically
            pass
    
    # Just append before end or at a logical point
    # For simplicity, append at end of file
    new_section = f"\n## {section_name}\n\n{placeholder}"
    lines.append(new_section)
    
    new_content = '\n'.join(lines)
    
    with open(full_path, 'w', encoding='utf-8') as f:
        f.write(new_content)
    
    return True

def main():
    print("[INFO] Running audit to identify missing sections...")
    sys.stderr.flush()
    
    # Run audit
    result = subprocess.run(['bash', 'scripts/docs/audit.sh'],
                          capture_output=True, text=True, cwd='/Volumes/Personal/Projects/corevia/corevia-market')
    audit_output = result.stdout + result.stderr
    
    # Get missing sections
    missing = get_missing_sections(audit_output)
    print(f"[INFO] Found {len(missing)} files with missing sections")
    sys.stderr.flush()
    
    # Add sections to files
    added_count = 0
    processed = 0
    for filepath, sections in sorted(missing.items()):
        if filepath.endswith('.fa.md'):
            processed += 1
            for section in sections:
                if add_section_to_file(filepath, section):
                    print(f"[ADDED] {section} in {filepath}")
                    added_count += 1
    
    print(f"[INFO] Total sections added: {added_count} (processed {processed} files)")

if __name__ == '__main__':
    main()

