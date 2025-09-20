//*****************************************************************************
//** 3508. Implement Router                                         leetcode **
//*****************************************************************************
//** Packets flow, but memory’s tight,                                       **
//** A queue ensures they leave in right.                                    **
//** With hashes guarding duplicates near,                                   **
//** Counts are found with searches clear.                                   **
//*****************************************************************************

// ---------- Packet ----------
typedef struct {
    int source;
    int destination;
    int timestamp;
} Packet;

// ---------- HashSet for duplicates ----------
typedef struct Node {
    int s, d, t;
    struct Node* next;
} Node;

#define HASH_SIZE 200003

typedef struct {
    Node* table[HASH_SIZE];
} HashSet;

static unsigned long hashKey(int s, int d, int t) {
    return ((unsigned long)s * 1315423911u ^ (unsigned long)d * 2654435761u ^ (unsigned long)t) % HASH_SIZE;
}

static HashSet* createHashSet() {
    HashSet* hs = (HashSet*)malloc(sizeof(HashSet));
    memset(hs->table, 0, sizeof(hs->table));
    return hs;
}

static bool hashContains(HashSet* hs, int s, int d, int t) {
    unsigned long h = hashKey(s, d, t);
    Node* cur = hs->table[h];
    while (cur) {
        if (cur->s == s && cur->d == d && cur->t == t) return true;
        cur = cur->next;
    }
    return false;
}

static void hashInsert(HashSet* hs, int s, int d, int t) {
    unsigned long h = hashKey(s, d, t);
    Node* node = (Node*)malloc(sizeof(Node));
    node->s = s; node->d = d; node->t = t;
    node->next = hs->table[h];
    hs->table[h] = node;
}

static void hashRemove(HashSet* hs, int s, int d, int t) {
    unsigned long h = hashKey(s, d, t);
    Node* cur = hs->table[h], *prev = NULL;
    while (cur) {
        if (cur->s == s && cur->d == d && cur->t == t) {
            if (prev) prev->next = cur->next;
            else hs->table[h] = cur->next;
            free(cur);
            return;
        }
        prev = cur;
        cur = cur->next;
    }
}

static void freeHashSet(HashSet* hs) {
    for (int i = 0; i < HASH_SIZE; i++) {
        Node* cur = hs->table[i];
        while (cur) {
            Node* tmp = cur;
            cur = cur->next;
            free(tmp);
        }
    }
    free(hs);
}

// ---------- Dynamic array for timestamps ----------
typedef struct {
    int* arr;
    int size;
    int cap;
} Vec;

static Vec* vecCreate() {
    Vec* v = (Vec*)malloc(sizeof(Vec));
    v->size = 0;
    v->cap = 4;
    v->arr = (int*)malloc(sizeof(int) * v->cap);
    return v;
}

static void vecPush(Vec* v, int val) {
    if (v->size == v->cap) {
        v->cap *= 2;
        v->arr = (int*)realloc(v->arr, sizeof(int) * v->cap);
    }
    v->arr[v->size++] = val;
}

static void vecFree(Vec* v) {
    free(v->arr);
    free(v);
}

// ---------- Hash map destination -> Vec ----------
typedef struct DNode {
    int key;
    Vec* vec;
    int forwarded; // index of first active packet
    struct DNode* next;
} DNode;

#define DMAP_SIZE 200003

typedef struct {
    DNode* table[DMAP_SIZE];
} DMap;

static unsigned long hashDest(int d) {
    return ((unsigned long)d * 2654435761u) % DMAP_SIZE;
}

static DMap* createDMap() {
    DMap* m = (DMap*)malloc(sizeof(DMap));
    memset(m->table, 0, sizeof(m->table));
    return m;
}

static DNode* getDNode(DMap* m, int d) {
    unsigned long h = hashDest(d);
    DNode* cur = m->table[h];
    while (cur) {
        if (cur->key == d) return cur;
        cur = cur->next;
    }
    DNode* node = (DNode*)malloc(sizeof(DNode));
    node->key = d;
    node->vec = vecCreate();
    node->forwarded = 0;
    node->next = m->table[h];
    m->table[h] = node;
    return node;
}

static void freeDMap(DMap* m) {
    for (int i = 0; i < DMAP_SIZE; i++) {
        DNode* cur = m->table[i];
        while (cur) {
            DNode* tmp = cur;
            cur = cur->next;
            vecFree(tmp->vec);
            free(tmp);
        }
    }
    free(m);
}

// ---------- Router ----------
typedef struct {
    Packet* packets;
    int cap;
    int size;
    int head;
    int tail;
    HashSet* set;
    DMap* dmap;
} Router;

Router* routerCreate(int memoryLimit) {
    Router* obj = (Router*)malloc(sizeof(Router));
    obj->packets = (Packet*)malloc(sizeof(Packet) * memoryLimit);
    obj->cap = memoryLimit;
    obj->size = 0;
    obj->head = 0;
    obj->tail = 0;
    obj->set = createHashSet();
    obj->dmap = createDMap();
    return obj;
}

bool routerAddPacket(Router* obj, int source, int destination, int timestamp) {
    if (hashContains(obj->set, source, destination, timestamp)) return false;

    if (obj->size == obj->cap) {
        Packet* old = &obj->packets[obj->head];
        hashRemove(obj->set, old->source, old->destination, old->timestamp);
        DNode* dn = getDNode(obj->dmap, old->destination);
        dn->forwarded++;
        obj->head = (obj->head + 1) % obj->cap;
        obj->size--;
    }

    obj->packets[obj->tail].source = source;
    obj->packets[obj->tail].destination = destination;
    obj->packets[obj->tail].timestamp = timestamp;
    obj->tail = (obj->tail + 1) % obj->cap;
    obj->size++;

    hashInsert(obj->set, source, destination, timestamp);
    DNode* dn = getDNode(obj->dmap, destination);
    vecPush(dn->vec, timestamp);
    return true;
}

int* routerForwardPacket(Router* obj, int* retSize) {
    if (obj->size == 0) {
        *retSize = 0;
        return NULL;
    }
    Packet* p = &obj->packets[obj->head];
    int* res = (int*)malloc(sizeof(int) * 3);
    res[0] = p->source;
    res[1] = p->destination;
    res[2] = p->timestamp;

    hashRemove(obj->set, p->source, p->destination, p->timestamp);
    DNode* dn = getDNode(obj->dmap, p->destination);
    dn->forwarded++;
    obj->head = (obj->head + 1) % obj->cap;
    obj->size--;

    *retSize = 3;
    return res;
}

static int lowerBound(int* arr, int l, int r, int target) {
    while (l < r) {
        int mid = (l + r) / 2;
        if (arr[mid] < target) l = mid + 1;
        else r = mid;
    }
    return l;
}

int routerGetCount(Router* obj, int destination, int startTime, int endTime) {
    DNode* dn = getDNode(obj->dmap, destination);
    int* arr = dn->vec->arr;
    int n = dn->vec->size;
    int k = dn->forwarded;
    if (k >= n) return 0;
    int i = lowerBound(arr, k, n, startTime);
    int j = lowerBound(arr, k, n, endTime + 1);
    return j - i;
}

void routerFree(Router* obj) {
    if (!obj) return;
    free(obj->packets);
    freeHashSet(obj->set);
    freeDMap(obj->dmap);
    free(obj);
}

/**
 * Your Router struct will be instantiated and called as such:
 * Router* obj = routerCreate(memoryLimit);
 * bool param_1 = routerAddPacket(obj, source, destination, timestamp);
 
 * int* param_2 = routerForwardPacket(obj, retSize);
 
 * int param_3 = routerGetCount(obj, destination, startTime, endTime);
 
 * routerFree(obj);
*/