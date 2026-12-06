import sys

PIPE = r'\\.\pipe\yanhand'


def send(cmd):
    with open(PIPE, 'r+b', buffering=0) as f:
        f.write((cmd + '\n').encode('utf-8'))
        f.flush()
        return f.read(4096).decode('utf-8', 'replace').strip()


if __name__ == '__main__':
    print(send(' '.join(sys.argv[1:])))
