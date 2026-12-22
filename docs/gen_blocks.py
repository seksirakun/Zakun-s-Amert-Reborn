import io, json, sys, os

if len(sys.argv) != 2:
    sys.exit('usage: python docs/gen_blocks.py <zamert-catalog.json from LabAPI/configs/ZAMERT of a server>')

catalog = json.load(io.open(sys.argv[1], encoding='utf-8-sig'))
repo = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
translations = {code: json.load(io.open(os.path.join(repo, 'ZAMERT', 'Nextgen', 'Lang', code + '.json'), encoding='utf-8'))
                for code in ('ru', 'zh', 'ko')}

PAGES = {
    'en': dict(lang='En', title='All blocks', intro='Everything the studio offers. Titles are shown as the studio shows them. Generated from the block list of the server.',
               blocks='Blocks', events='Events', functions='Functions', values='Ready-made values', params='Fields', gives='Gives', block='Block', event='Event', what='What it does', name='Name', waits='may wait', adv='advanced',
               nav='[Manual](index.md) · [Quickstart](quickstart.md) · [Mods](mods.md) · [Cookbook](cookbook.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [Panels and SCP:SL 15.0](game15.md) · [All blocks](blocks.md) · [Commands and config](commands.md) · [For developers](developers.md)'),
    'tr': dict(lang='Tr', title='Bütün bloklar', intro='Stüdyonun sunduğu her şey. Adlar stüdyodaki gibidir. Sunucunun blok listesinden üretildi.',
               blocks='Bloklar', events='Olaylar', functions='Fonksiyonlar', values='Hazır değerler', params='Alanlar', gives='Verdikleri', block='Blok', event='Olay', what='Ne yapar', name='Ad', waits='bekleyebilir', adv='gelişmiş',
               nav='[Kılavuz](index.md) · [Hızlı başlangıç](quickstart.md) · [Modlar](mods.md) · [Tarifler](cookbook.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Paneller ve SCP:SL 15.0](game15.md) · [Bütün bloklar](blocks.md) · [Komutlar ve ayarlar](commands.md) · [Geliştiriciler](developers.md)'),
    'ru': dict(lang='ru', title='Все блоки', intro='Всё, что есть в студии. Названия такие же, как в студии на русском языке. Создано из списка блоков сервера.',
               blocks='Блоки', events='События', functions='Функции', values='Готовые значения', params='Поля', gives='Даёт', block='Блок', event='Событие', what='Что делает', name='Название', waits='может ждать', adv='для опытных',
               nav='[Руководство](index.md) · [Быстрый старт](quickstart.md) · [Моды](mods.md) · [Рецепты](cookbook.md) · [Студия](studio.md) · [Значения](values.md) · [Определения](definitions.md) · [Пакеты](packages.md) · [Панели и SCP:SL 15.0](game15.md) · [Все блоки](blocks.md) · [Команды и настройки](commands.md) · [Разработчикам](developers.md)'),
    'zh': dict(lang='zh', title='全部积木', intro='工作室提供的全部内容。名称与中文界面的工作室一致。由服务器的积木列表生成。',
               blocks='积木', events='事件', functions='函数', values='现成的值', params='字段', gives='提供', block='积木', event='事件', what='说明', name='名称', waits='可能等待', adv='高级',
               nav='[手册](index.md) · [快速上手](quickstart.md) · [模组](mods.md) · [范例](cookbook.md) · [工作室](studio.md) · [值](values.md) · [定义](definitions.md) · [扩展包](packages.md) · [面板与 SCP:SL 15.0](game15.md) · [全部积木](blocks.md) · [命令与配置](commands.md) · [开发者](developers.md)'),
    'ko': dict(lang='ko', title='모든 블록', intro='스튜디오가 제공하는 모든 것입니다. 이름은 한국어 스튜디오에 표시되는 그대로입니다. 서버의 블록 목록에서 생성되었습니다.',
               blocks='블록', events='이벤트', functions='함수', values='기본 제공 값', params='입력란', gives='제공', block='블록', event='이벤트', what='설명', name='이름', waits='기다릴 수 있음', adv='고급',
               nav='[설명서](index.md) · [빠른 시작](quickstart.md) · [모드](mods.md) · [예제](cookbook.md) · [스튜디오](studio.md) · [값](values.md) · [정의](definitions.md) · [패키지](packages.md) · [패널과 SCP:SL 15.0](game15.md) · [모든 블록](blocks.md) · [명령어와 설정](commands.md) · [개발자용](developers.md)'),
}

def text(t, lang):
    if not t:
        return ''
    if lang in translations:
        return (translations[lang].get(t.get('En')) or t.get('En') or '').strip()
    return (t.get(lang) or t.get('En') or '').strip()

def cell(s):
    return s.replace('|', '\\|').replace('\n', ' ')

categories = sorted(catalog['Categories'], key=lambda c: c.get('Order', 999))

for code, page in PAGES.items():
    lang = page['lang']
    out = ['# ' + page['title'], '', page['nav'], '', page['intro'], '']
    out += ['## ' + page['blocks'], '']
    for category in categories:
        actions = [a for a in catalog['Actions'] if a['Category'] == category['Id'] and not a.get('ParentTypes')]
        if not actions:
            continue
        out += ['### ' + text(category['Title'], lang), '', '| ' + page['block'] + ' | ' + page['params'] + ' | ' + page['what'] + ' |', '|---|---|---|']
        for a in sorted(actions, key=lambda a: text(a.get('Title'), lang)):
            fields = ', '.join(text(p.get('Label'), lang) or p['Name'] for p in a.get('Params', []))
            notes = []
            if a.get('Advanced'):
                notes.append(page['adv'])
            if a.get('Waits'):
                notes.append(page['waits'])
            help_ = text(a.get('Help'), lang)
            if notes:
                help_ = (help_ + ' *(' + ', '.join(notes) + ')*').strip()
            out.append('| **' + cell(text(a.get('Title'), lang)) + '** | ' + cell(fields) + ' | ' + cell(help_) + ' |')
        out.append('')

    out += ['## ' + page['events'], '']
    for category in categories:
        events = [e for e in catalog['Events'] if e['Category'] == category['Id']]
        if not events:
            continue
        out += ['### ' + text(category['Title'], lang), '', '| ' + page['event'] + ' | ' + page['gives'] + ' | ' + page['what'] + ' |', '|---|---|---|']
        for e in sorted(events, key=lambda e: text(e.get('Title'), lang)):
            gives = ', '.join('`' + v['Name'] + '`' for v in e.get('Values', []))
            help_ = text(e.get('Help'), lang)
            if e.get('Advanced'):
                help_ = (help_ + ' *(' + page['adv'] + ')*').strip()
            out.append('| **' + cell(text(e.get('Title'), lang)) + '** | ' + gives + ' | ' + cell(help_) + ' |')
        out.append('')

    out += ['## ' + page['functions'], '', '| ' + page['name'] + ' | ' + page['what'] + ' |', '|---|---|']
    for f in sorted(catalog['Functions'], key=lambda f: f['Name'].lower()):
        signature = f['Name'] + '(' + ', '.join(p['Name'] for p in f.get('Params', [])) + ')'
        out.append('| `' + signature + '` | ' + cell(text(f.get('Help'), lang)) + ' |')
    out += ['', '## ' + page['values'], '', '| ' + page['name'] + ' | ' + page['what'] + ' |', '|---|---|']
    for g in catalog['Globals']:
        out.append('| `' + g['Name'] + '` | ' + cell(text(g.get('Help'), lang)) + ' |')
    out.append('')

    path = os.path.join(repo, 'docs', code, 'blocks.md')
    with io.open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(out))
    print(code, len(out), 'lines')
