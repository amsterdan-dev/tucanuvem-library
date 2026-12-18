FROM python:3.13-slim
RUN pip install --no-cache-dir ansible-core==2.20.2
ENV HOME=/tmp ANSIBLE_LOCAL_TEMP=/tmp/ansible
WORKDIR /obra
ENTRYPOINT ["ansible-playbook"]
